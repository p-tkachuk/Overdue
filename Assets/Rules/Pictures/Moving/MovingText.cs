using System;
using System.Collections.Generic;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>The text of a moving picture's file: settings at its head, and blocks with their own.</summary>
    internal sealed class MovingText
    {
        private const string MARK = "ATD1";
        private const string BITMAP = "!bitmap";
        private const string FRAME = "!frame";
        private const char REMARK = '#';
        private const char EQUALS = '=';

        private static readonly char[] BLANKS = { ' ', '\t' };
        private static readonly char[] LINE_ENDS = { '\r', '\n' };

        private readonly List<Settings> bitmaps = new List<Settings>();
        private readonly List<Settings> frames = new List<Settings>();

        private MovingText()
        {
        }

        /// <summary>What is said before the first block.</summary>
        public Settings Head { get; } = new Settings();

        /// <summary>The blocks that name a picture, in their order.</summary>
        public IReadOnlyList<Settings> Bitmaps => bitmaps;

        /// <summary>The blocks that describe a frame, in their order.</summary>
        public IReadOnlyList<Settings> Frames => frames;

        /// <summary>Whether a file is a moving picture, by the mark that it begins with.</summary>
        public static bool IsMoving(byte[] file) => file.AsSpan().StartsWith(GameText.ENCODING.GetBytes(MARK));

        /// <summary>Passes over all lines that are no settings.</summary>
        public static MovingText Read(byte[] file)
        {
            var text = new MovingText();
            Settings block = text.Head;
            string[] lines = GameText.ENCODING.GetString(file).Split(LINE_ENDS, StringSplitOptions.RemoveEmptyEntries);

            // The first line is the mark.
            for (int number = 1; number < lines.Length; number++)
            {
                string line = lines[number];
                if (line[0] != REMARK)
                {
                    block = text.ReadLine(line, block);
                }
            }

            return text;
        }

        // Gives the block to which the next lines belong.
        private Settings ReadLine(string line, Settings block)
        {
            string firstWord = FirstWord(line);
            if (firstWord == BITMAP || firstWord == FRAME)
            {
                var begun = new Settings();
                (firstWord == BITMAP ? bitmaps : frames).Add(begun);
                return begun;
            }

            int middle = line.IndexOf(EQUALS);
            string value = middle < 0 ? string.Empty : FirstWord(line.Substring(middle + 1));
            if (value.Length > 0)
            {
                block.Set(line.Substring(0, middle).Trim(BLANKS), value);
            }

            return block;
        }

        private static string FirstWord(string text)
        {
            string trimmed = text.Trim(BLANKS);
            int end = trimmed.IndexOfAny(BLANKS);
            return end < 0 ? trimmed : trimmed.Substring(0, end);
        }
    }
}
