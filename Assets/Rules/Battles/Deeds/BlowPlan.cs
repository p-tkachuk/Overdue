using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>A blow as it was chosen: who strikes where, and in which way.</summary>
    internal sealed class BlowPlan
    {
        /// <param name="record">Null for his plain blow.</param>
        public BlowPlan(Fighter by, Spot spot, bool isBeat, GameRecord record)
        {
            By = by;
            Spot = spot;
            IsBeat = isBeat;
            Record = record;
        }

        public Fighter By { get; }

        /// <summary>The spot that is struck, whoever stands there.</summary>
        public Spot Spot { get; }

        /// <summary>Whether he strikes from beside. Else he shoots from afar.</summary>
        public bool IsBeat { get; }

        /// <summary>What says what it carries and how it is shown; null for his plain blow.</summary>
        public GameRecord Record { get; }
    }
}
