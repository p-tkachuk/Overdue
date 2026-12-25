using System;
using System.Numerics;
using System.Text;

namespace Overdue.Tests
{
    /// <summary>An entity as a save has it. What nobody sets is as in most of them.</summary>
    internal sealed class WrittenEntity
    {
        public const int NOBODY = 16777215;
        private const int BYTES = 2204;
        private const int FIELD = 80;

        public WrittenEntity(int number, string name)
        {
            Number = number;
            Whole(0, number).Three(112, Vector3.One).Whole(1644, NOBODY).Whole(1680, NOBODY).Text(1398, name);
        }

        public int Number { get; }

        public byte[] Bytes { get; } = new byte[BYTES];

        /// <summary>The block about how it walks, 436 bytes; null for none.</summary>
        public byte[] Walk { get; private set; }

        public WrittenEntity Whole(int at, int value) => Put(at, BitConverter.GetBytes(value));

        public WrittenEntity Float(int at, float value) => Put(at, BitConverter.GetBytes(value));

        public WrittenEntity Three(int at, Vector3 value) =>
            Float(at, value.X).Float(at + 4, value.Y).Float(at + 8, value.Z);

        /// <summary>Writes a text, a zero, and behind it something that means nothing.</summary>
        public WrittenEntity Text(int at, string text)
        {
            byte[] field = new byte[FIELD];
            byte[] letters = Encoding.ASCII.GetBytes(text);
            letters.CopyTo(field, 0);
            if (letters.Length + 1 < FIELD)
            {
                field[letters.Length + 1] = (byte)'?';
            }

            return Put(at, field);
        }

        public WrittenEntity At(float x, float y, float z) => Three(124, new Vector3(x, y, z));

        public WrittenEntity Named(string name) => Text(1078, name);

        public WrittenEntity Target(string name) => Text(998, name);

        /// <summary>When it does what comes next.</summary>
        public WrittenEntity Next(float seconds) => Float(1772, seconds);

        public WrittenEntity Model(string model) => Text(1318, model);

        /// <summary>What it was asked to play.</summary>
        public WrittenEntity Plays(int number, char letter, int bits, int frame = 0)
        {
            Put(2124, new[] { (byte)3, (byte)number, (byte)letter });
            Put(2128, BitConverter.GetBytes((ushort)bits));
            return Put(2130, BitConverter.GetBytes((ushort)frame));
        }

        /// <summary>Gives it a block about how it walks, with these numbers of four bytes in it.</summary>
        public WrittenEntity Walks(params (int At, object Value)[] numbers)
        {
            Walk = new byte[436];
            BitConverter.GetBytes(1).CopyTo(Walk, 0);
            BitConverter.GetBytes(Number).CopyTo(Walk, 4);
            foreach ((int at, object value) in numbers)
            {
                byte[] bytes = value is int whole ? BitConverter.GetBytes(whole)
                    : BitConverter.GetBytes(Convert.ToSingle(value));
                bytes.CopyTo(Walk, at * 4);
            }

            return this;
        }

        private WrittenEntity Put(int at, byte[] bytes)
        {
            bytes.CopyTo(Bytes, at);
            return this;
        }
    }
}
