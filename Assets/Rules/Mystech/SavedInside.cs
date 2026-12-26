using System;
using System.Buffers.Binary;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>What is inside a device as a save has it, and as the device's thing has it all the time.</summary>
    internal static class SavedInside
    {
        private const int LENGTH = 268;
        private const int BYTES_OF_NUMBER = 4;

        // Where the numbers of the slots begin. The bugs are at the beginning.
        private const int OPEN = 116;
        private const int COSTS = 164;
        private const int OUTPUTS = 212;

        /// <param name="value">What a thing has as its inside; null for nothing.</param>
        /// <returns>Null for what is no inside.</returns>
        public static Inside Read(OwnValue value)
        {
            if (value?.Bytes == null || value.Bytes.Length != LENGTH)
            {
                return null;
            }

            var inside = new Inside(value.Whole, value.Bytes);
            for (int slot = 0; slot < Inside.SLOTS; slot++)
            {
                inside.SetOpen(slot, BinaryPrimitives.ReadInt32LittleEndian(NumberOf(slot, OPEN, value.Bytes)) != 0);
            }

            for (int place = 0; place < Inside.PLACES; place++)
            {
                if (!SavedBug.TryRead(BugAt(place, value.Bytes), out Bug? bug))
                {
                    return null;
                }

                inside[place] = bug;
            }

            return inside;
        }

        /// <param name="figures">The same device, with what its slots cost and put out.</param>
        public static OwnValue Write(Inside inside, Device figures, BugFacts facts)
        {
            var bytes = new byte[LENGTH];
            inside.Bytes?.CopyTo(bytes, 0);
            for (int place = 0; place < Inside.PLACES; place++)
            {
                SavedBug.Write(BugAt(place, bytes), inside[place], facts);
            }

            for (int slot = 0; slot < Inside.SLOTS; slot++)
            {
                DeviceSlot has = figures.Slot(slot / Device.COLUMNS, slot % Device.COLUMNS);
                BinaryPrimitives.WriteInt32LittleEndian(NumberOf(slot, OPEN, bytes), has.IsOpen ? 1 : 0);
                BinaryPrimitives.WriteInt32LittleEndian(NumberOf(slot, COSTS, bytes), has.Cost);
                BinaryPrimitives.WriteInt32LittleEndian(NumberOf(slot, OUTPUTS, bytes), has.Output);
            }

            return new OwnValue(OwnValue.INSIDE, inside.Number, bytes);
        }

        private static Span<byte> BugAt(int place, byte[] bytes) =>
            bytes.AsSpan(place * SavedBug.BYTES, SavedBug.BYTES);

        private static Span<byte> NumberOf(int slot, int from, byte[] bytes) =>
            bytes.AsSpan(from + slot * BYTES_OF_NUMBER, BYTES_OF_NUMBER);
    }
}
