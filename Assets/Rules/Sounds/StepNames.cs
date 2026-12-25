using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Sounds
{
    /// <summary>The names of the recordings of steps, and who has some of his own.</summary>
    internal static class StepNames
    {
        /// <summary>
        /// The kinds of floor that sound in a way of their own. Of several that a picture is in the first counts.
        /// </summary>
        public static readonly IReadOnlyList<string> FLOORS = new[]
        {
            "wood", "metal", "stone", "carpet", "ice", "snow", "hollow", "puddle", "gravel", "leaves", "grass", "sand",
            "water",
        };

        private const string BEGINNING = "player/footsteps/wk_";
        private const string FIRST = "_01.wav";
        private const string SECOND = "_02.wav";
        private const string RARE = "_03.wav";
        private const string CHARACTER = "character_";
        private const string ANYBODY = "default";

        // Whoever's name begins so has recordings of his own. Whoever is called just as one of the last two does not
        // step: he rolls or floats, and that is one recording.
        private static readonly string[] STEPPING = { "grumpos", "paco", "stiletto", "rho" };
        private static readonly string[] ROLLING = { "pal", "democratus" };
        private static readonly string[] OWN = STEPPING.Concat(ROLLING).ToArray();
        private static readonly string[] ROLLS = ROLLING.Select(kind => BEGINNING + kind + FIRST).ToArray();

        /// <summary>All recordings that the game is sure to have.</summary>
        public static IEnumerable<string> All => FLOORS.Concat(STEPPING).Append(ANYBODY)
            .SelectMany(kind => new[] { FIRST, SECOND, RARE }, (kind, number) => BEGINNING + kind + number)
            .Concat(ROLLS);

        /// <summary>One of the recordings of a floor, or of somebody who has steps of his own.</summary>
        /// <param name="kind">What <see cref="FLOORS"/> or <see cref="Of"/> has.</param>
        public static string Recording(string kind, bool isRare, bool isFirst) =>
            BEGINNING + kind + (isRare ? RARE : isFirst ? FIRST : SECOND);

        /// <summary>How somebody steps where the floor says nothing.</summary>
        public static string Of(Entity entity) => Array.Find(OWN, kind => IsCalled(entity, kind)) ?? ANYBODY;

        /// <summary>What somebody is heard with all the time that he walks; null for one who steps.</summary>
        public static string RollOf(Entity entity)
        {
            for (int index = 0; index < ROLLING.Length; index++)
            {
                if (IsCalled(entity, ROLLING[index])
                    && entity.Kind.Name.Length == CHARACTER.Length + ROLLING[index].Length)
                {
                    return ROLLS[index];
                }
            }

            return null;
        }

        private static bool IsCalled(Entity entity, string who)
        {
            string name = entity.Kind?.Name;
            return name != null && name.StartsWith(CHARACTER, StringComparison.OrdinalIgnoreCase)
                && string.Compare(name, CHARACTER.Length, who, 0, who.Length, StringComparison.OrdinalIgnoreCase) == 0;
        }
    }
}
