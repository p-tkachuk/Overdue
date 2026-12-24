using System;
using Overdue.Stories;

namespace Overdue.Levels
{
    /// <summary>
    /// How somebody comes into a level, and what of the story decides how he finds it. Made by Play; read by the part
    /// Levels while it makes the level.
    /// </summary>
    public sealed class Arrival
    {
        /// <summary>
        /// The number that a variable of the dialogs has, by its name in any case; 0 for one that nobody has set. The
        /// level's own dialog has not run yet. Null when there is no story, and then all are 0.
        /// </summary>
        public Func<string, float> Variable { get; set; }

        /// <summary>What does not come back. Null when there is no story, and then nothing is gone.</summary>
        public Gone Gone { get; set; }

        /// <summary>
        /// The name of the entrance that was asked for, as the way that leads here writes it; null when none was.
        /// </summary>
        public string Entrance { get; set; }

        /// <summary>
        /// The class of the one who leads the party. Null when a map is only looked at, and then nobody leads.
        /// </summary>
        public string Leader { get; set; }
    }
}
