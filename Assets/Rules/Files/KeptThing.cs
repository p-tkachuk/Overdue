using System.Threading;

namespace Overdue.Files
{
    /// <summary>
    /// One thing of a <see cref="Kept{T}"/>, from when it is asked for the first time until it is let go. What says that
    /// it is guarded is only used while the lock of its keeper is held.
    /// </summary>
    internal sealed class KeptThing<T> where T : class
    {
        private volatile bool isRead;
        private volatile bool isForGood;
        private long lastAsked;

        /// <param name="path">As it was first written.</param>
        public KeptThing(string path)
        {
            Path = path;
        }

        public string Path { get; }

        /// <summary>Whether reading it is over, with or without success. From then on it does not change.</summary>
        public bool IsRead => isRead;

        /// <summary>The thing; null when there is none, or it could not be read, or has not been yet.</summary>
        public T Value { get; private set; }

        /// <summary>How many bytes it takes up.</summary>
        public long Size { get; private set; }

        /// <summary>When it was last asked for: the higher, the later.</summary>
        public long LastAsked
        {
            get => Volatile.Read(ref lastAsked);
            set => Volatile.Write(ref lastAsked, value);
        }

        /// <summary>Whether it is never let go of.</summary>
        public bool IsForGood
        {
            get => isForGood;
            set => isForGood = value;
        }

        /// <summary>Whether a thread has taken it on. Guarded.</summary>
        public bool IsBegun { get; set; }

        /// <summary>Whether it was asked for ahead before it was read. Guarded.</summary>
        public bool IsAwaited { get; set; }

        /// <summary>Ends the reading. Guarded.</summary>
        public void Finish(T value, long size)
        {
            Value = value;
            Size = size;

            // Last, as others look at it without the lock.
            isRead = true;
        }
    }
}
