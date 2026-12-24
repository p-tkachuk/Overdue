using System;

namespace Overdue.Settings
{
    /// <summary>One of the player's settings.</summary>
    internal sealed class Setting
    {
        private const string FOR_WALKING = "u_e_";
        private const string FOR_STANDING = "u_i_";
        private const string FOR_PROGRAM = "u_";

        // Both ends of a range are this when there is none.
        private const float NO_END = -1f;

        /// <param name="lowest">The one end of its range; -1 for both ends when it has none.</param>
        /// <param name="start">Its value at first.</param>
        public Setting(string name, float lowest, float highest, float start)
        {
            Name = name;
            Lowest = lowest;
            Highest = highest;
            Start = start;
            (Use, Variable) = name.StartsWith(FOR_WALKING, StringComparison.Ordinal)
                ? (SettingsFor.Walking, name.Substring(FOR_WALKING.Length))
                : name.StartsWith(FOR_STANDING, StringComparison.Ordinal)
                    ? (SettingsFor.Standing, name.Substring(FOR_STANDING.Length))
                    : (SettingsFor.Program, name.Substring(FOR_PROGRAM.Length));
        }

        public string Name { get; }

        public SettingsFor Use { get; }

        /// <summary>The variable that has its value while it is in use.</summary>
        public string Variable { get; }

        public float Start { get; }

        public float Lowest { get; }

        public float Highest { get; }

        public bool HasRange => Lowest != NO_END || Highest != NO_END;
    }
}
