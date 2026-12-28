using System;
using System.Threading;
using System.Threading.Tasks;

namespace Overdue.Flow
{
    /// <summary>
    /// Does behind the game what takes long: one thing after the other, in the order in which they were given. All here
    /// is asked from one thread.
    /// </summary>
    internal sealed class WorkBehind
    {
        private readonly Action<string> log;

        // Each piece of work begins when the one before is over.
        private Task last = Task.CompletedTask;

        /// <param name="log">Is told from the other thread what went wrong with a piece of work.</param>
        public WorkBehind(Action<string> log)
        {
            this.log = log;
        }

        /// <summary>
        /// Gives one more piece of work, and does not wait for it. It must not need the thread that gives it, neither
        /// at once nor by an "await": that one may be in <see cref="Wait"/>, and then both would wait for ever.
        /// </summary>
        /// <param name="what">What the log calls it.</param>
        public void Add(string what, Action work) =>
            // On a thread of its own, so that it gets its turn whatever else keeps those busy that are shared.
            last = last.ContinueWith(
                before => Do(what, work), CancellationToken.None, TaskContinuationOptions.LongRunning,
                TaskScheduler.Default);

        /// <summary>Waits until all is over that was given before, however long that takes.</summary>
        public void Wait() => last.Wait();

        private void Do(string what, Action work)
        {
            try
            {
                work();
            }
            catch (Exception problem)
            {
                // Whatever it is: nobody else would hear of it, and what comes behind has to be done all the same.
                log($"{what} failed: {problem}");
            }
        }
    }
}
