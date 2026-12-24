using System;
using System.Collections.Concurrent;
using System.Threading;

namespace Overdue.Tests
{
    /// <summary>
    /// Reads made-up things, each of which is the text of its path. It keeps in mind what it was asked for, and can be
    /// made to wait.
    /// </summary>
    internal sealed class MadeUpReading
    {
        private static readonly TimeSpan LONG = TimeSpan.FromSeconds(10);

        private readonly ConcurrentDictionary<string, ManualResetEventSlim> gates =
            new ConcurrentDictionary<string, ManualResetEventSlim>();

        /// <summary>Every path that was read, in the order in which that was begun.</summary>
        public ConcurrentQueue<string> Begun { get; } = new ConcurrentQueue<string>();

        /// <summary>From now on, reading the path waits until it is opened.</summary>
        public void Close(string path) => gates[path] = new ManualResetEventSlim(false);

        public void Open(string path) => gates[path].Set();

        public void OpenAll()
        {
            foreach (ManualResetEventSlim gate in gates.Values)
            {
                gate.Set();
            }
        }

        public string Read(string path)
        {
            Begun.Enqueue(path);
            if (gates.TryGetValue(path, out ManualResetEventSlim gate))
            {
                gate.Wait(LONG);
            }

            return path switch
            {
                "none" => null,
                "broken" => throw new InvalidOperationException("it is torn"),
                _ => "thing " + path,
            };
        }
    }
}
