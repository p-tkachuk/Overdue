using System;
using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>A bug as the blocks of a save have it.</summary>
    internal static class SavedBug
    {
        public const int BYTES = 6;

        // Where each stands.
        private const int KIND = 0;
        private const int NODES = 1;
        private const int LINES = 2;
        private const int COUNT = 4;

        // Stands for the kind where there is no bug.
        private const byte NOBODY = 17;

        private const int BITS_OF_BYTE = 8;

        /// <returns>False when it is of a kind that there is not.</returns>
        public static bool TryRead(ReadOnlySpan<byte> bytes, out Bug? bug)
        {
            int kind = bytes[KIND];
            bug = BugFacts.IsKind(kind) ? new Bug(kind, (Nodes)bytes[NODES] & Nodes.All) : (Bug?)null;
            return bug != null || kind == NOBODY;
        }

        /// <param name="bytes">Those of the bug alone; whatever they are, all of them are written.</param>
        /// <param name="bug">Null for none.</param>
        public static void Write(Span<byte> bytes, Bug? bug, BugFacts facts)
        {
            bytes.Clear();
            if (!(bug is Bug one))
            {
                bytes[KIND] = NOBODY;
                return;
            }

            bytes[KIND] = (byte)one.Kind;
            bytes[NODES] = (byte)one.Nodes;
            bytes[COUNT] = (byte)one.Count;
            IReadOnlyList<BugLine> lines = facts.Lines(one);
            for (int line = 0; line < lines.Count; line++)
            {
                int number = lines[line].Number;
                bytes[LINES + number / BITS_OF_BYTE] |= (byte)(1 << (number % BITS_OF_BYTE));
            }
        }
    }
}
