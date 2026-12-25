using System;
using System.IO;
using System.IO.Compression;
using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>Unpacks a save, which is packed with gzip.</summary>
    internal static class Packing
    {
        // The largest known save has 2.3 million.
        private const int MOST_BYTES = 64000000;

        private const int BYTES_AT_ONCE = 81920;

        /// <exception cref="InvalidDataException">
        /// It is not packed like that, or not wholly there, or far larger than a save.
        /// </exception>
        public static byte[] Unpack(byte[] file)
        {
            byte[] plain;
            try
            {
                plain = Inflate(file);
            }
            catch (IOException error)
            {
                // Unity's .NET says it so when the packing is broken. All is in memory, so it cannot be the disk.
                throw new InvalidDataException($"The packing is broken: {error.Message}", error);
            }

            // At its end the packing says how much there was. .NET takes no notice when a file ends before that.
            FormatGuard.Require(
                file.AsSpan().LastIndexOf(BitConverter.GetBytes(plain.Length)) >= 0, "The file ends too soon.");
            return plain;
        }

        private static byte[] Inflate(byte[] file)
        {
            using var packed = new GZipStream(new MemoryStream(file, false), CompressionMode.Decompress);
            using var plain = new MemoryStream();
            var some = new byte[BYTES_AT_ONCE];
            int count;
            while ((count = packed.Read(some, 0, some.Length)) > 0)
            {
                plain.Write(some, 0, count);
                FormatGuard.Require(plain.Length <= MOST_BYTES, "The file unpacks to more than a save can have.");
            }

            return plain.ToArray();
        }
    }
}
