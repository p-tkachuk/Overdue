using System;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>
    /// Adds commands to a table so that each finds the level that was entered last, and him whom it is for.
    /// </summary>
    internal sealed class OrderBook
    {
        private readonly ICommands table;
        private readonly Func<EnteredLevel> entered;

        /// <param name="entered">Gives the level that the commands go to; null while there is none.</param>
        public OrderBook(ICommands table, Func<EnteredLevel> entered)
        {
            this.table = table;
            this.entered = entered;
        }

        /// <summary>A command that does nothing while there is no level.</summary>
        public void Add(string name, Action<EnteredLevel, ICall> order) =>
            table.Add(name, call =>
            {
                EnteredLevel level = entered();
                if (level != null)
                {
                    order(level, call);
                }
            });

        /// <summary>A command whose first word is a handle. It does nothing when that means nobody.</summary>
        public void AddForSomebody(string name, Action<EnteredLevel, Entity, ICall> order) =>
            Add(name, (level, call) =>
            {
                Entity who = level.Finder.ByHandle(call.Number(0));
                if (who != null)
                {
                    order(level, who, call);
                }
            });

        /// <summary>A command that can change a party.</summary>
        public void AddForParties(string name, Action<EnteredLevel, ICall> order) =>
            Add(name, (level, call) =>
            {
                level.Parties.Characters.BeginChange();
                order(level, call);
            });

        /// <summary>A command that looks for somebody. It answers also while there is no level.</summary>
        /// <param name="answer">Which word names the variable for the answer.</param>
        public void AddSearch(string name, int answer, Func<EnteredLevel, ICall, Entity> search) =>
            table.Add(name, call =>
            {
                EnteredLevel level = entered();
                call.AnswerWho(answer, level == null ? null : search(level, call));
            });

        /// <summary>A command of which nothing can be seen, so that it is not taken for unknown.</summary>
        public void AddUnseen(string name) => table.Add(name, call => { });
    }
}
