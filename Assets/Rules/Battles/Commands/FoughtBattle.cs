using System;
using System.Linq;
using Overdue.Asking;

namespace Overdue.Battles
{
    /// <summary>
    /// The battle that goes on, for the commands that ask about it and change it. A command keeps to the one with which
    /// it began, also when that is over before the command is.
    /// </summary>
    internal sealed class FoughtBattle
    {
        private readonly Action<string> log;

        public FoughtBattle(Battle battle, ICourse course, Action<string> log)
        {
            Record = battle;
            Course = course;
            this.log = log;
        }

        public Battle Record { get; }

        public ICourse Course { get; }

        /// <summary>Whether it has ended since. Then nothing more is asked of its course.</summary>
        public bool IsOver { get; set; }

        /// <summary>The spot whose number an argument is. That there is none is a line in the log.</summary>
        /// <returns>Null for none.</returns>
        public Spot SpotOf(ICall call, int index)
        {
            int number = call.Whole(index);
            Spot spot = Record.SpotOf(number);
            if (spot == null)
            {
                LogMissing(call, "spot " + number);
            }

            return spot;
        }

        /// <summary>The same for a fighter.</summary>
        public Fighter FighterOf(ICall call, int index)
        {
            int number = call.Whole(index);
            Fighter fighter = FighterOf(number);
            if (fighter == null)
            {
                LogMissing(call, "fighter " + number);
            }

            return fighter;
        }

        /// <summary>The fighter of a number; null for none, which is nothing to log.</summary>
        public Fighter FighterOf(int number) => Record.Fighters.FirstOrDefault(one => one.Number == number);

        /// <summary>Somebody has named something that there is not.</summary>
        public void LogMissing(ICall call, string what) => log($"{call.Name}: there is no {what} in {Record.Name}.");
    }
}
