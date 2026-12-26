using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>What the game's tables say about bugs.</summary>
    internal sealed class BugTables
    {
        private const int BYTES_OF_KIND = 32;
        private const int COLOUR = 15;
        private const int OPPOSITE = 24;
        private const int OUTPUT = 28;

        private const int BYTES_OF_NODE = 8;
        private const int BYTES_OF_LINE = 4;
        private const int LINES = 12;

        // The table of multipliers has a row for each colour and a column for each kind of node.
        private const int COLOURS = 8;
        private const int COLUMNS = 8;
        private const int BYTES_OF_NUMBER = 4;

        private const float MULTIPLIER_OF_WILD = 2f;

        private readonly float[] multipliers;

        private BugTables(IReadOnlyList<BugKind> kinds, float[] multipliers, IReadOnlyList<BugLine> lines)
        {
            Kinds = kinds;
            this.multipliers = multipliers;
            Lines = lines;
        }

        public IReadOnlyList<BugKind> Kinds { get; }

        /// <summary>All lines, in the order in which they are drawn.</summary>
        public IReadOnlyList<BugLine> Lines { get; }

        /// <returns>Null when one of the tables is missing or broken.</returns>
        public static BugTables Read(IGameTexts texts)
        {
            byte[] kinds = texts.Table("Bugs");
            byte[] columns = texts.Table("NodeColumns");
            byte[] multipliers = texts.Table("NodeMultipliers");
            byte[] order = texts.Table("LineOrder");
            byte[] ends = texts.Table("LineEnds");
            if (kinds.Length != Bug.KINDS * BYTES_OF_KIND || columns.Length != Bug.NODES * BYTES_OF_NODE
                || multipliers.Length != COLOURS * COLUMNS * BYTES_OF_NUMBER || order.Length != LINES
                || ends.Length != LINES * BYTES_OF_LINE)
            {
                return null;
            }

            return new BugTables(
                Enumerable.Range(0, Bug.KINDS).Select(kind => KindIn(kinds, kind, texts)).ToArray(),
                Enumerable.Range(0, Bug.KINDS * Bug.NODES).Select(at => MultiplierIn(
                    multipliers, at / Bug.NODES, kinds[at / Bug.NODES * BYTES_OF_KIND + COLOUR],
                    columns[at % Bug.NODES * BYTES_OF_NODE])).ToArray(),
                order.Where(number => number < LINES).Select(number => LineIn(ends, number))
                    .Where(line => line.From < Bug.NODES && line.To < Bug.NODES).ToArray());
        }

        public float Multiplier(int kind, int node) => multipliers[kind * Bug.NODES + node];

        private static BugKind KindIn(byte[] kinds, int kind, IGameTexts texts)
        {
            int at = kind * BYTES_OF_KIND;
            int opposite = kinds[at + OPPOSITE];
            return new BugKind(
                texts.Text("BugName" + kind), texts.Text("BugCode" + kind),
                opposite < Bug.KINDS ? opposite : (int?)null,
                BinaryPrimitives.ReadInt32LittleEndian(kinds.AsSpan(at + OUTPUT)));
        }

        // Some of the kinds that nobody gets have a colour without a row.
        private static float MultiplierIn(byte[] multipliers, int kind, int colour, int column)
        {
            if (kind == Bug.WILD)
            {
                return MULTIPLIER_OF_WILD;
            }

            return colour < COLOURS && column < COLUMNS
                ? BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(
                    multipliers.AsSpan((colour * COLUMNS + column) * BYTES_OF_NUMBER)))
                : 0f;
        }

        private static BugLine LineIn(byte[] ends, int number) =>
            new BugLine(number, ends[number * BYTES_OF_LINE], ends[number * BYTES_OF_LINE + 1]);
    }
}
