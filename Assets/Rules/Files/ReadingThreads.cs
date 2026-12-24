using System;
using System.Collections.Generic;
using System.Threading;

namespace Overdue.Files
{
    /// <summary>A few threads that take work in the order in which it is given.</summary>
    internal sealed class ReadingThreads<TWork> : IDisposable
    {
        private const int COUNT = 4;

        private readonly Action<TWork> work;
        private readonly Thread[] threads = new Thread[COUNT];

        /// <summary>What no thread has taken yet. It is also the lock for all that changes here.</summary>
        private readonly Queue<TWork> waiting = new Queue<TWork>();
        private bool isEnded;

        /// <param name="work">Does one piece of work, for several threads at once. It throws nothing.</param>
        public ReadingThreads(string name, Action<TWork> work)
        {
            this.work = work;
            for (int index = 0; index < COUNT; index++)
            {
                // In the background, so that they do not hold up the end of the program.
                threads[index] = new Thread(Run) { Name = name, IsBackground = true };
                threads[index].Start();
            }
        }

        /// <summary>Has a piece of work done when a thread is free.</summary>
        public void Add(TWork piece)
        {
            lock (waiting)
            {
                waiting.Enqueue(piece);
                Monitor.Pulse(waiting);
            }
        }

        /// <summary>Ends the threads after what they are doing now. What is still waiting is not begun.</summary>
        public void Dispose()
        {
            lock (waiting)
            {
                isEnded = true;
                waiting.Clear();
                Monitor.PulseAll(waiting);
            }

            foreach (Thread thread in threads)
            {
                thread.Join();
            }
        }

        private void Run()
        {
            while (TryTake(out TWork piece))
            {
                work(piece);
            }
        }

        /// <summary>Waits for the next piece of work; false when there will be none any more.</summary>
        private bool TryTake(out TWork piece)
        {
            lock (waiting)
            {
                while (!isEnded && waiting.Count == 0)
                {
                    Monitor.Wait(waiting);
                }

                piece = isEnded ? default : waiting.Dequeue();
                return !isEnded;
            }
        }
    }
}
