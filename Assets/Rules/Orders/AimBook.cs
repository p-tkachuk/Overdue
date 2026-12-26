using System;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>
    /// Adds commands to a table so that each finds the level that was entered last. One does nothing, and answers
    /// nothing, while there is no level and when its line has too few words.
    /// </summary>
    internal sealed class AimBook
    {
        private readonly ICommands table;
        private readonly Func<AimedLevel> entered;

        /// <param name="entered">Gives the level that the commands go to; null while there is none.</param>
        public AimBook(ICommands table, Func<AimedLevel> entered)
        {
            this.table = table;
            this.entered = entered;
        }

        /// <param name="words">How many words the line has at least, behind the name of the command.</param>
        public void Add(string name, int words, Action<AimedLevel, ICall> order) =>
            table.Add(name, call =>
            {
                AimedLevel level = entered();
                if (level != null && call.Count >= words)
                {
                    order(level, call);
                }
            });

        /// <summary>A command whose first word is a handle. It does nothing either when that means nobody.</summary>
        /// <param name="words">As in <see cref="Add"/>, with the handle.</param>
        public void AddForSomebody(string name, int words, Action<AimedLevel, Entity, ICall> order) =>
            Add(name, words, (level, call) =>
            {
                Entity who = level.Finder.ByHandle(call.Number(0));
                if (who != null)
                {
                    order(level, who, call);
                }
            });
    }
}
