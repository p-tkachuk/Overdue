using System;
using System.Buffers.Binary;
using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>The numbers that a file begins with, which say how much of everything there is, and where.</summary>
    internal abstract class FileHeader
    {
        private readonly byte[] file;

        protected FileHeader(byte[] file, int length)
        {
            FormatGuard.Require(file.Length >= length, "The model ends within its header.");
            this.file = file;
        }

        protected int Short(int at) => BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(at));

        protected int Number(int at) => BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at));

        protected int Count(int at, int least, string what)
        {
            int count = Number(at);
            FormatGuard.Require(count >= least, $"The model has {count} {what}.");
            return count;
        }

        /// <summary>Where a table begins, which lies inside the file.</summary>
        /// <remarks>One that has nothing in it is not read, so it may begin anywhere.</remarks>
        protected int Table(int at, int count, int size, string what)
        {
            int start = Number(at);
            if (count > 0)
            {
                FormatGuard.RequireRange(file.Length, start, (long)count * size, what);
            }

            return start;
        }
    }
}
