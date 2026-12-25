using System;
using System.Buffers.Binary;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>
    /// A stretch of a save that is being written: what <see cref="Piece"/> reads can be written here at the same
    /// places. Whoever asks knows that it is long enough.
    /// </summary>
    internal readonly struct Draft
    {
        private readonly byte[] data;
        private readonly int start;

        /// <param name="data">Is changed. The stretch goes to its end.</param>
        public Draft(byte[] data, int start)
        {
            this.data = data;
            this.start = start;
        }

        private Span<byte> this[int at] => data.AsSpan(start + at);

        public void Byte(int at, int number) => data[start + at] = unchecked((byte)number);

        /// <summary>A number of two bytes. What does not fit into them is dropped.</summary>
        public void Short(int at, int number) =>
            BinaryPrimitives.WriteUInt16LittleEndian(this[at], unchecked((ushort)number));

        public void Whole(int at, int number) => BinaryPrimitives.WriteInt32LittleEndian(this[at], number);

        public void Number(int at, float number) => Whole(at, BitConverter.SingleToInt32Bits(number));

        /// <summary>The number that stands there by now.</summary>
        public float NumberAt(int at) =>
            BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(this[at]));

        /// <summary>Three numbers one behind the other.</summary>
        public void Three(int at, Vector3 three)
        {
            Number(at, three.X);
            Number(at + Piece.NUMBER_SIZE, three.Y);
            Number(at + 2 * Piece.NUMBER_SIZE, three.Z);
        }

        /// <summary>Sets some bits of a whole number, or takes them away. The others stay.</summary>
        public void Bits(int at, int bits, bool areSet)
        {
            int before = BinaryPrimitives.ReadInt32LittleEndian(this[at]);
            Whole(at, areSet ? before | bits : before & ~bits);
        }

        /// <summary>
        /// Writes a text into a field of a fixed size, and zeros behind it. What is too long is cut, so that there is
        /// one zero at least.
        /// </summary>
        /// <param name="text">Null is as good as an empty one.</param>
        public void Field(int at, int size, string text)
        {
            text ??= string.Empty;
            int length = Math.Min(text.Length, size - 1);
            this[at].Slice(length, size - length).Clear();
            GameText.ENCODING.GetBytes(text, 0, length, data, start + at);
        }
    }
}
