using System;
using System.Buffers.Binary;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>
    /// A stretch of an unpacked save, with the numbers and texts at places in it. Whoever asks knows that it is long
    /// enough.
    /// </summary>
    internal readonly struct Piece
    {
        /// <summary>How many bytes a number has, whole or not.</summary>
        public const int NUMBER_SIZE = 4;

        /// <summary>The same for a long whole number.</summary>
        public const int LONG_SIZE = 8;

        private readonly byte[] data;
        private readonly int start;

        public Piece(byte[] data, int start, int length)
        {
            this.data = data;
            this.start = start;
            Length = length;
        }

        public int Length { get; }

        /// <summary>From a place on, to its end.</summary>
        public Piece From(int at) => Part(at, Length - at);

        public Piece Part(int at, int length) => new Piece(data, start + at, length);

        /// <summary>This and what stands right behind it in the file.</summary>
        public Piece With(in Piece next) => new Piece(data, start, Length + next.Length);

        public byte Byte(int at) => data[start + at];

        public int Whole(int at) => BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(start + at));

        /// <summary>A whole number of eight bytes.</summary>
        public long Long(int at) => BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(start + at));

        /// <summary>A number of two bytes without a sign.</summary>
        public int Short(int at) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(start + at));

        /// <summary>A number that need not be whole; 0 for what is none, or without an end.</summary>
        public float Number(int at)
        {
            float number = BitConverter.Int32BitsToSingle(Whole(at));
            return float.IsNaN(number) || float.IsInfinity(number) ? 0f : number;
        }

        /// <summary>Three numbers that stand one behind the other.</summary>
        public Vector3 Three(int at) =>
            new Vector3(Number(at), Number(at + NUMBER_SIZE), Number(at + 2 * NUMBER_SIZE));

        /// <summary>The text in a field of a fixed size; empty when nothing is in it.</summary>
        public string Field(int at, int size) => GameText.ReadFixed(data, start + at, size);

        /// <summary>All of it as a text that ends with the first 0.</summary>
        public string EndedText() => Field(0, Length);

        /// <summary>All of it as a text.</summary>
        public string Text() => GameText.ENCODING.GetString(data, start, Length);

        public byte[] Copy() => data.AsSpan(start, Length).ToArray();
    }
}
