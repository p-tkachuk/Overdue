using System;
using System.Threading;

namespace Overdue.Files
{
    /// <summary>
    /// A table that lies in one of the game's programs. It is read once, when it is asked for the first time.
    /// </summary>
    internal sealed class ProgramTable
    {
        private readonly Lazy<byte[]> value;

        /// <param name="position">How many bytes of the program come before it.</param>
        /// <param name="length">In bytes.</param>
        public ProgramTable(GameProgram program, long position, long length)
        {
            value = new Lazy<byte[]>(
                () => Read(program.Content, position, length), LazyThreadSafetyMode.ExecutionAndPublication);
        }

        /// <summary>The table; empty when the copy does not have it.</summary>
        public byte[] Value => value.Value;

        private static byte[] Read(byte[] program, long position, long length)
        {
            if (program == null || length > program.Length || position > program.Length - length)
            {
                return Array.Empty<byte>();
            }

            var table = new byte[length];
            Array.Copy(program, position, table, 0, length);
            return table;
        }
    }
}
