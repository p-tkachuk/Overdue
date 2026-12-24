using System.IO;

namespace Overdue.Basics
{
    /// <summary>Reading from streams, which may give less at a time than was asked for.</summary>
    public static class Streams
    {
        /// <summary>Reads until the buffer is full or the stream ends, and returns the number of bytes read.</summary>
        public static int Fill(Stream stream, byte[] buffer)
        {
            int total = 0;
            int read;
            while (total < buffer.Length && (read = stream.Read(buffer, total, buffer.Length - total)) > 0)
            {
                total += read;
            }

            return total;
        }
    }
}
