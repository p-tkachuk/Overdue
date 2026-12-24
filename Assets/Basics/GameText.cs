using System;
using System.Text;

namespace Overdue.Basics
{
    /// <summary>Text in the installed files: one byte a letter, in Latin-1.</summary>
    public static class GameText
    {
        private const int LATIN_1_CODE_PAGE = 28591;

        public static readonly Encoding ENCODING = Encoding.GetEncoding(LATIN_1_CODE_PAGE);

        /// <summary>Reads a field of a fixed size that ends at its first zero byte.</summary>
        public static string ReadFixed(byte[] data, int offset, int fieldLength)
        {
            int terminator = Array.IndexOf(data, (byte)0, offset, fieldLength);
            int length = terminator < 0 ? fieldLength : terminator - offset;
            return ENCODING.GetString(data, offset, length);
        }
    }
}
