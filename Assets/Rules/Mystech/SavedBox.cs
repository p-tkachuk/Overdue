using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>A box as a save has it: the places of all kinds, the device of each bug, and the petals.</summary>
    internal sealed class SavedBox
    {
        private const int PLACES = Bug.KINDS * BugBox.PLACES;
        private const int BYTES_OF_NUMBER = 4;

        // Where each begins.
        private const int DEVICES = PLACES * SavedBug.BYTES;
        private const int PETALS = DEVICES + PLACES * BYTES_OF_NUMBER;
        private const int LENGTH = PETALS + BYTES_OF_NUMBER;

        private readonly BugFacts facts;

        public SavedBox(BugFacts facts)
        {
            this.facts = facts;
        }

        /// <exception cref="InvalidDataException">It is no such block. The box stays as it was.</exception>
        public void Read(byte[] block, BugBox box)
        {
            if (block.Length != LENGTH)
            {
                throw new InvalidDataException($"The block of the bugs has {block.Length} bytes and not {LENGTH}.");
            }

            var bugs = new Bug?[PLACES];
            for (int place = 0; place < PLACES; place++)
            {
                if (!SavedBug.TryRead(block.AsSpan(place * SavedBug.BYTES, SavedBug.BYTES), out bugs[place]))
                {
                    throw new InvalidDataException($"The bug in place {place} is of no kind that there is.");
                }
            }

            for (int kind = 0; kind < Bug.KINDS; kind++)
            {
                box.Of(kind).Clear();
            }

            for (int place = 0; place < PLACES; place++)
            {
                // One among those of another kind is left out.
                if (bugs[place] is Bug bug && bug.Kind == place / BugBox.PLACES)
                {
                    box.Of(bug.Kind).Add(new BoxedBug(bug, BinaryPrimitives.ReadInt32LittleEndian(
                        block.AsSpan(DEVICES + place * BYTES_OF_NUMBER))));
                }
            }

            box.Petals = BinaryPrimitives.ReadInt32LittleEndian(block.AsSpan(PETALS));
        }

        public byte[] Write(BugBox box)
        {
            var block = new byte[LENGTH];
            for (int place = 0; place < PLACES; place++)
            {
                IList<BoxedBug> ofKind = box.Of(place / BugBox.PLACES);
                int among = place % BugBox.PLACES;
                BoxedBug boxed = among < ofKind.Count ? ofKind[among] : null;
                SavedBug.Write(block.AsSpan(place * SavedBug.BYTES, SavedBug.BYTES), boxed?.Bug, facts);
                BinaryPrimitives.WriteInt32LittleEndian(
                    block.AsSpan(DEVICES + place * BYTES_OF_NUMBER), boxed?.Device ?? 0);
            }

            BinaryPrimitives.WriteInt32LittleEndian(block.AsSpan(PETALS), box.Petals);
            return block;
        }
    }
}
