using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Overdue.Play
{
    /// <summary>
    /// Has things read that a level needs later, while the player goes about in it: one after the other, and nothing as
    /// long as anything else is being read, so that nobody waits for it. What it does not get to is read when it is
    /// needed.
    /// </summary>
    internal sealed class ReadingOn
    {
        // In the first frames of a level everything in it is made ready to be drawn. What another thread does then makes
        // them longer.
        private const int FRAMES_BEFORE = 10;

        private readonly Parts parts;

        // Each asks for one thing, or does something short with one that has been read.
        private readonly Queue<Action> steps = new Queue<Action>();

        // Who is to find out what there is to ask for, and in how many frames. Null when he is asked, and without a level.
        private Func<IEnumerable<Action>> find;
        private int framesBefore;

        // Finds it out, on another thread. Null when that is done, and without a level.
        private Task<List<Action>> finding;

        public ReadingOn(Parts parts)
        {
            this.parts = parts;
        }

        /// <summary>A level has been entered.</summary>
        /// <param name="find">
        /// Gives the steps, those first that are wanted first. It is asked on another thread, and must look at nothing
        /// that changes while the level runs. The steps themselves are run in <see cref="Frame"/>.
        /// </param>
        public void Enter(Func<IEnumerable<Action>> find)
        {
            this.find = find;
            framesBefore = FRAMES_BEFORE;
        }

        /// <summary>The level is left. What is being read is finished all the same.</summary>
        public void Leave()
        {
            find = null;
            finding = null;
            steps.Clear();
        }

        /// <summary>Asked at the end of each frame in which the level goes on.</summary>
        public void Frame()
        {
            if (find != null && framesBefore-- == 0)
            {
                Func<IEnumerable<Action>> finder = find;
                finding = Task.Run(() => finder().ToList());
                find = null;
            }

            if (finding != null && finding.IsCompleted)
            {
                Take(finding);
                finding = null;
            }

            // One whose thing is there already asks for nothing, and the next one has its turn at once.
            while (parts.IsReady && steps.Count > 0)
            {
                steps.Dequeue()();
            }
        }

        private void Take(Task<List<Action>> found)
        {
            if (found.IsCompletedSuccessfully)
            {
                found.Result.ForEach(steps.Enqueue);
            }
            else
            {
                parts.Log($"Nothing is read ahead for what comes in this level: {found.Exception?.InnerException?.Message}");
            }
        }
    }
}
