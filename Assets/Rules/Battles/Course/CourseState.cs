using System;
using Overdue.Dialogs;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// The battle that goes on, and what all who see to its course share: its time, its entries, and whether it has
    /// ended. After its end nothing more is done but to run entries that somebody asks for.
    /// </summary>
    internal sealed class CourseState
    {
        private IDialogsRun dialogs;

        public Story Story { get; private set; }

        public Battle Battle { get; private set; }

        /// <summary>Who is told when it is decided.</summary>
        public ICourse Course { get; private set; }

        /// <summary>
        /// Whether the battle has ended. Any entry can end it, so this is asked again behind each one, and behind all
        /// that can run one.
        /// </summary>
        public bool IsOver => Battle.Phase == Phase.Closing;

        public void Begin(Story story, Battle battle, ICourse course, IDialogsRun dialogs)
        {
            Story = story;
            Battle = battle;
            Course = course;
            this.dialogs = dialogs;
        }

        public void StopTime() => Battle.Stops++;

        /// <summary>Takes one stop away, whose ever it is.</summary>
        public void LetTimeGoOn() => Battle.Stops = Math.Max(0, Battle.Stops - 1);

        /// <summary>Runs the entry that a block has under a key, in every phase.</summary>
        /// <param name="block">Null for the spot of one who has none.</param>
        public void Tell(Block block, string key)
        {
            if (block != null && block.Words.TryGetValue(key, out string entry))
            {
                dialogs.Run(entry);
            }
        }

        /// <summary>The same for something that is done only while the battle goes on.</summary>
        /// <returns>Whether it still does behind the entry.</returns>
        public bool TellAndGoOn(Block block, string key)
        {
            Tell(block, key);
            return !IsOver;
        }

        /// <summary>
        /// What is to be done when something is over that begins now. It is not done any more when this battle has
        /// ended by then, or when another one has begun.
        /// </summary>
        public Action Later(Action what)
        {
            Battle begun = Battle;
            return () =>
            {
                if (Battle == begun && !IsOver)
                {
                    what();
                }
            };
        }
    }
}
