using System;
using System.Linq;
using System.Threading;
using Overdue.Basics;

namespace Overdue.Files
{
    /// <summary>
    /// A text that lies in one of the game's programs. It is read once, when it is asked for the first time.
    /// </summary>
    internal sealed class ProgramText
    {
        private const int MOST_LETTERS = 1000;

        /// <summary>The first letter that is no control character.</summary>
        private const char FIRST_PRINTED = ' ';

        private static readonly char[] LINE_BREAKS = { '\r', '\n' };

        private readonly Lazy<string> value;

        /// <param name="position">How many bytes of the program come before it.</param>
        /// <param name="letters">After how many letters it ends at the latest; null when only a 0 ends it.</param>
        public ProgramText(GameProgram program, long position, long? letters)
        {
            value = new Lazy<string>(
                () => Read(program.Content, position, letters), LazyThreadSafetyMode.ExecutionAndPublication);
        }

        /// <summary>The text; null when the copy does not have it.</summary>
        public string Value => value.Value;

        private static string Read(byte[] program, long position, long? letters)
        {
            if (program == null || position >= program.Length)
            {
                return null;
            }

            int start = (int)position;
            int end = Array.IndexOf(program, (byte)0, start);
            int most = (end < 0 ? program.Length : end) - start;
            if (letters <= most)
            {
                end = start + (int)letters.Value;
            }

            if (end < 0)
            {
                return null;
            }

            string text = GameText.ENCODING.GetString(program, start, end - start).TrimEnd(LINE_BREAKS);
            return text.Length > 0 && text.Length <= MOST_LETTERS && text.All(CanBeInText) ? text : null;
        }

        private static bool CanBeInText(char letter) =>
            letter >= FIRST_PRINTED || letter == '\t' || Array.IndexOf(LINE_BREAKS, letter) >= 0;
    }
}
