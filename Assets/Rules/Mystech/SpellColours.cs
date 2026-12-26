using System;
using System.Buffers.Binary;
using System.Linq;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>
    /// What colours make of a spell: that of its user and that of its target, each with those of the bugs.
    /// </summary>
    internal sealed class SpellColours
    {
        private const string LIMITS = "ColorLevels";
        private const string MULTIPLIERS = "DefenderMultipliers";
        private const int SIZE = sizeof(int);
        private const int COLUMNS = 8;
        private const int WHITE = 6;

        // The last row of the limits has no column for black.
        private const int LIMIT_COUNT = COLUMNS * (WHITE + 1) - 1;
        private const int MULTIPLIER_COUNT = COLUMNS * COLUMNS;

        private const string COLOUR = "color";

        // Purple has two names.
        private static readonly (string Name, int Number)[] NAMES =
        {
            ("red", 0), ("yellow", 1), ("green", 2), ("cyan", 3), ("blue", 4), ("purple", 5), ("magenta", 5),
            ("white", WHITE),
        };

        // Row by row: a row for each colour of somebody, a column for each kind of bugs.
        private readonly int[] limits;
        private readonly float[] multipliers;

        private SpellColours(int[] limits, float[] multipliers)
        {
            this.limits = limits;
            this.multipliers = multipliers;
        }

        /// <returns>Null when one of the tables is not there or has another length.</returns>
        public static SpellColours Read(IGameTexts texts)
        {
            int[] limits = NumbersOf(texts.Table(LIMITS));
            int[] multipliers = NumbersOf(texts.Table(MULTIPLIERS));
            return limits?.Length != LIMIT_COUNT || multipliers?.Length != MULTIPLIER_COUNT
                ? null : new SpellColours(limits, multipliers.Select(BitConverter.Int32BitsToSingle).ToArray());
        }

        /// <summary>The colour of a member or a monster, from 0 to 6.</summary>
        /// <param name="somebody">The record; null for none.</param>
        /// <returns>Null for no colour.</returns>
        public static int? Of(GameRecord somebody)
        {
            string colour = somebody?.Text(COLOUR);
            foreach ((string name, int number) in NAMES)
            {
                if (string.Equals(name, colour, StringComparison.OrdinalIgnoreCase))
                {
                    return number;
                }
            }

            return null;
        }

        /// <summary>How far somebody of a colour can go with a bug, from 0 to 4.</summary>
        public int LimitOf(int colour, Bug bug)
        {
            // Black and wild ones go by white.
            int limit = limits[colour * COLUMNS + Math.Clamp(bug.Kind, 0, WHITE)];
            return Math.Clamp(limit, 0, RowLimits.MOST);
        }

        /// <summary>How much more or less a spell does to somebody of a colour.</summary>
        /// <param name="colour">Null for none, which changes nothing.</param>
        /// <param name="kind">That of the spell, from 0 to 7.</param>
        public float MultiplierOf(int? colour, int kind) =>
            colour is int row ? multipliers[row * COLUMNS + kind] : 1f;

        // Null for a table that does not end with a whole number.
        private static int[] NumbersOf(byte[] table)
        {
            if (table.Length % SIZE != 0)
            {
                return null;
            }

            var numbers = new int[table.Length / SIZE];
            for (int at = 0; at < numbers.Length; at++)
            {
                numbers[at] = BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(at * SIZE));
            }

            return numbers;
        }
    }
}
