using System;
using System.Buffers.Binary;
using System.IO;
using Overdue.Basics;

namespace Overdue.Dialogs
{
    /// <summary>Reads a file from its beginning on, one thing behind the other.</summary>
    internal sealed class FileBytes
    {
        private readonly byte[] file;
        private int at;

        public FileBytes(byte[] file)
        {
            this.file = file;
        }

        /// <exception cref="InvalidDataException">The file ends before, as with all others here.</exception>
        public byte Byte() => Take(sizeof(byte))[0];

        public short Short() => BinaryPrimitives.ReadInt16LittleEndian(Take(sizeof(short)));

        public ushort UShort() => BinaryPrimitives.ReadUInt16LittleEndian(Take(sizeof(ushort)));

        public uint UInt() => BinaryPrimitives.ReadUInt32LittleEndian(Take(sizeof(uint)));

        public ulong ULong() => BinaryPrimitives.ReadUInt64LittleEndian(Take(sizeof(ulong)));

        public float Float() =>
            BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(Take(sizeof(int))));

        /// <summary>The number of an entry; 0 for none.</summary>
        public int Entry() => unchecked((int)UInt());

        /// <summary>Null when there is none.</summary>
        public string Text()
        {
            uint length = UInt();
            if (length == 0)
            {
                return null;
            }

            // The last byte is a zero.
            return GameText.ENCODING.GetString(Take(length).Slice(0, (int)length - 1));
        }

        /// <summary>The same, but an empty one when there is none.</summary>
        public string TextOrEmpty() => Text() ?? string.Empty;

        private ReadOnlySpan<byte> Take(long length)
        {
            // Asked for every number of a file, so a message is only made when one is needed.
            if (length > file.Length - at)
            {
                throw new InvalidDataException($"It ends at {file.Length}, before {length} bytes that begin at {at}.");
            }

            var taken = new ReadOnlySpan<byte>(file, at, (int)length);
            at += (int)length;
            return taken;
        }
    }
}
