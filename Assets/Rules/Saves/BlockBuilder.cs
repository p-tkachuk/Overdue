using System;
using System.IO;
using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>Writes a stretch of a save from nothing, one thing behind the other.</summary>
    internal sealed class BlockBuilder
    {
        private const int BITS_OF_BYTE = 8;

        private readonly MemoryStream stream = new MemoryStream();

        /// <summary>A block of zeros, with its head.</summary>
        /// <param name="size">Without the head.</param>
        public static byte[] Empty((uint Module, uint Kind) kind, int size) =>
            new BlockBuilder().Bytes(new byte[size]).ToBlock(kind);

        public BlockBuilder Byte(int number)
        {
            stream.WriteByte(unchecked((byte)number));
            return this;
        }

        public BlockBuilder Whole(int number) => Whole(number, Piece.NUMBER_SIZE);

        /// <summary>A whole number of eight bytes.</summary>
        public BlockBuilder Long(long number) => Whole(number, Piece.LONG_SIZE);

        /// <summary>The letters of a text and nothing else.</summary>
        public BlockBuilder Letters(string text) => Bytes(GameText.ENCODING.GetBytes(text));

        /// <summary>A text with its length before it.</summary>
        /// <param name="text">Null is as good as an empty one.</param>
        public BlockBuilder Text(string text)
        {
            // Two that stand for one letter can become one byte, so it is these that are counted.
            byte[] letters = GameText.ENCODING.GetBytes(text ?? string.Empty);
            return Whole(letters.Length).Bytes(letters);
        }

        /// <summary>A text with a 0 behind it and no length.</summary>
        /// <param name="text">Null is as good as an empty one.</param>
        public BlockBuilder Ended(string text) => Bytes(GameText.ENCODING.GetBytes(text ?? string.Empty)).Byte(0);

        /// <summary>A text with a 0 behind it, which its length counts too.</summary>
        /// <param name="text">Null is as good as an empty one.</param>
        public BlockBuilder EndedText(string text)
        {
            byte[] letters = new BlockBuilder().Ended(text).ToArray();
            return Whole(letters.Length).Bytes(letters);
        }

        public BlockBuilder Number(float number) => Whole(BitConverter.SingleToInt32Bits(number));

        public BlockBuilder Bytes(byte[] bytes)
        {
            stream.Write(bytes, 0, bytes.Length);
            return this;
        }

        /// <summary>All that was written.</summary>
        public byte[] ToArray() => stream.ToArray();

        /// <summary>The same as the content of a block, with the head of that before it.</summary>
        public byte[] ToBlock((uint Module, uint Kind) kind) => new BlockBuilder()
            .Whole(unchecked((int)kind.Module)).Whole(unchecked((int)kind.Kind)).Whole((int)stream.Length)
            .Bytes(ToArray()).ToArray();

        private BlockBuilder Whole(long number, int size)
        {
            for (int index = 0; index < size; index++)
            {
                stream.WriteByte(unchecked((byte)(number >> (index * BITS_OF_BYTE))));
            }

            return this;
        }
    }
}
