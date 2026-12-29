using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace Overdue.Files
{
    /// <summary>
    /// Things decoded from files, which are read ahead on other threads and kept from level to level. All members may be
    /// called from several threads at once, except <see cref="EndLevel"/> and <see cref="Dispose"/>.
    /// </summary>
    public sealed class Kept<T> : IKept<T>, IDisposable where T : class
    {
        private static readonly char[] LINE_BREAKS = { '\r', '\n' };

        private readonly Func<string, T> read;
        private readonly Func<T, long> sizeOf;
        private readonly long most;
        private readonly Action<string> log;

        /// <summary>All that was asked for and not let go. What has been read is found here without a lock.</summary>
        private readonly ConcurrentDictionary<string, KeptThing<T>> things;

        /// <summary>
        /// The lock for beginning and ending to read, which wakes those who wait for a thing. It is never held while
        /// something is read.
        /// </summary>
        private readonly object gate = new object();
        private readonly ReadingThreads<KeptThing<T>> threads;

        /// <summary>How many things were asked for ahead and have not been read.</summary>
        private int awaited;

        /// <summary>How many times something was asked for, which tells what was asked for later.</summary>
        private long asked;

        /// <summary>The same when the last level ended.</summary>
        private long askedBeforeLevel;

        /// <param name="read">
        /// Makes the thing of a path, on any thread and for several paths at once. Gives null when there is no such file,
        /// and may throw anything.
        /// </param>
        /// <param name="sizeOf">How many bytes a thing takes up. Asked once for each.</param>
        /// <param name="most">How many bytes of things that a level did not ask for are kept at its end.</param>
        /// <param name="log">Takes a line for the log, on any thread.</param>
        /// <param name="goesByEnding">
        /// Whether paths that differ in their endings alone name different things. They do not where whoever reads looks
        /// for every ending by himself.
        /// </param>
        public Kept(
            Func<string, T> read, Func<T, long> sizeOf, long most, Action<string> log, bool goesByEnding = true)
        {
            things = new ConcurrentDictionary<string, KeptThing<T>>(new PathComparer(goesByEnding));
            this.read = read;
            this.sizeOf = sizeOf;
            this.most = most;
            this.log = log;
            threads = new ReadingThreads<KeptThing<T>>($"Reading {typeof(T).Name}", ReadIfNotBegun);
            ForReaders = new Untold(this);
        }

        /// <summary>
        /// The same things for one who reads a file on another thread and needs them for it. There waiting holds nobody
        /// up, so no line tells of it.
        /// </summary>
        public IKept<T> ForReaders { get; }

        public bool IsReady => Volatile.Read(ref awaited) == 0;

        public bool IsRead(string path) => things.TryGetValue(path, out KeptThing<T> thing) && thing.IsRead;

        public T Get(string path)
        {
            T thing = Find(path, out bool hadToWait);

            // What failed has its line already.
            if (hadToWait && thing != null)
            {
                log($"{path} had to be waited for: nobody asked for it ahead, or not early enough.");
            }

            return thing;
        }

        private T Find(string path, out bool hadToWait)
        {
            KeptThing<T> thing = Ask(path);
            hadToWait = false;
            if (thing.IsRead)
            {
                return thing.Value;
            }

            bool isMine;
            lock (gate)
            {
                if (thing.IsRead)
                {
                    return thing.Value;
                }

                isMine = TryBegin(thing);
                while (!isMine && !thing.IsRead)
                {
                    Monitor.Wait(gate);
                }
            }

            if (isMine)
            {
                Read(thing);
            }

            hadToWait = true;
            return thing.Value;
        }

        public void Ahead(string path)
        {
            KeptThing<T> thing = Ask(path);
            if (thing.IsRead)
            {
                return;
            }

            lock (gate)
            {
                if (thing.IsRead || thing.IsAwaited)
                {
                    return;
                }

                thing.IsAwaited = true;
                awaited++;
            }

            threads.Add(thing);
        }

        /// <summary>
        /// Reads a thing at once, on the thread that asks, and never lets go of it. <see cref="IsReady"/> does not wait for
        /// it. One that cannot be had is forgotten without a line, as nobody needs it yet: who does gets the line.
        /// </summary>
        public void KeepForGood(string path)
        {
            KeptThing<T> thing = Ask(path);
            thing.IsForGood = true;
            if (Find(path, out _) == null)
            {
                things.TryRemove(path, out _);
            }
        }

        /// <summary>
        /// Lets go what is too much, when a level has been left and before the next one asks for anything. What the level
        /// asked for stays, and so does what is kept for good. What failed is forgotten.
        /// </summary>
        public void EndLevel()
        {
            var others = new List<KeptThing<T>>();
            long size = 0;
            foreach (KeyValuePair<string, KeptThing<T>> named in things)
            {
                KeptThing<T> thing = named.Value;
                if (!thing.IsRead)
                {
                    // It is read all the same, and takes up nothing yet.
                    continue;
                }

                if (thing.Value == null)
                {
                    things.TryRemove(thing.Path, out _);
                }
                else if (thing.LastAsked <= askedBeforeLevel && !thing.IsForGood)
                {
                    others.Add(thing);
                    size += thing.Size;
                }
            }

            others.Sort((one, other) => one.LastAsked.CompareTo(other.LastAsked));
            for (int index = 0; index < others.Count && size > most; index++)
            {
                things.TryRemove(others[index].Path, out _);
                size -= others[index].Size;
            }

            askedBeforeLevel = Interlocked.Read(ref asked);
        }

        /// <summary>Ends the threads, once they have finished what they are reading.</summary>
        public void Dispose() => threads.Dispose();

        /// <summary>The thing of a path, new or not, which counts as asked for now.</summary>
        private KeptThing<T> Ask(string path)
        {
            if (!things.TryGetValue(path, out KeptThing<T> thing))
            {
                thing = things.GetOrAdd(path, new KeptThing<T>(path));
            }

            thing.LastAsked = Interlocked.Increment(ref asked);
            return thing;
        }

        /// <summary>Takes a thing on, unless another thread has. Only while the lock is held.</summary>
        private static bool TryBegin(KeptThing<T> thing)
        {
            bool isMine = !thing.IsBegun;
            thing.IsBegun = true;
            return isMine;
        }

        private void ReadIfNotBegun(KeptThing<T> thing)
        {
            bool isMine;
            lock (gate)
            {
                isMine = TryBegin(thing);
            }

            if (isMine)
            {
                Read(thing);
            }
        }

        private void Read(KeptThing<T> thing)
        {
            T value = null;
            long size = 0;
            string fault = "there is no such file";
            try
            {
                value = read(thing.Path);
                size = value == null ? 0 : sizeOf(value);
            }
            catch (Exception error)
            {
                value = null;
                fault = InOneLine(error.Message);
            }

            // Before it counts as read, so that whoever sees that finds the line.
            if (value == null && !thing.IsForGood)
            {
                log($"{thing.Path} cannot be had: {fault}");
            }

            lock (gate)
            {
                thing.Finish(value, size);
                awaited -= thing.IsAwaited ? 1 : 0;
                Monitor.PulseAll(gate);
            }
        }

        private static string InOneLine(string message) =>
            string.Join(" ", message.Split(LINE_BREAKS, StringSplitOptions.RemoveEmptyEntries));

        private sealed class Untold : IKept<T>
        {
            private readonly Kept<T> kept;

            public Untold(Kept<T> kept)
            {
                this.kept = kept;
            }

            public bool IsReady => kept.IsReady;

            public bool IsRead(string path) => kept.IsRead(path);

            public T Get(string path) => kept.Find(path, out _);

            public void Ahead(string path) => kept.Ahead(path);
        }
    }
}
