using System;
using System.Globalization;
using System.IO;

namespace Overdue.Battles
{
    /// <summary>
    /// The text of a battle's file, without its comments, which is taken from its beginning to its end. It knows
    /// letters, blanks and numbers; what they mean is known by those who take them.
    /// </summary>
    internal sealed class BattleFileText
    {
        private const char LINE_END = '\n';

        private readonly string text;
        private int at;

        public BattleFileText(string text) => this.text = text;

        public bool IsAtEnd => at == text.Length;

        public bool IsAtLineEnd => IsAtEnd || text[at] == LINE_END;

        public bool IsAtDigit => !IsAtEnd && IsDigit(text[at]);

        /// <summary>The line of the file that is being taken, counted from 1.</summary>
        public int Line { get; private set; } = 1;

        /// <summary>Blanks, tabs and the ends of lines.</summary>
        public static bool IsBlank(char letter) => letter == LINE_END || IsBlankInLine(letter);

        public bool IsAt(char letter) => !IsAtEnd && text[at] == letter;

        public void SkipBlanks() => TakeUntil(letter => !IsBlank(letter));

        /// <summary>Stays in front of the line's end.</summary>
        public void SkipBlanksInLine() => TakeUntil(letter => !IsBlankInLine(letter));

        /// <summary>Takes the letter if it is the next one.</summary>
        public bool TryTake(char letter)
        {
            bool isNext = IsAt(letter);
            if (isNext)
            {
                Step();
            }

            return isNext;
        }

        /// <summary>Takes the word if it comes next, in any case.</summary>
        public bool TryTake(string word)
        {
            bool isNext = string.Compare(text, at, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) == 0;
            if (isNext)
            {
                at += word.Length;
            }

            return isNext;
        }

        /// <summary>Takes a whole number, which can be below 0; nothing when none comes next.</summary>
        public bool TryTakeNumber(out int number)
        {
            int end = IsAt('-') ? at + 1 : at;
            while (end < text.Length && IsDigit(text[end]))
            {
                end++;
            }

            bool isNumber = int.TryParse(
                text.Substring(at, end - at), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number);
            if (isNumber)
            {
                at = end;
            }

            return isNumber;
        }

        /// <summary>Takes everything in front of the first letter that is such an end, or all that is left.</summary>
        public string TakeUntil(Func<char, bool> isEnd)
        {
            int start = at;
            while (!IsAtEnd && !isEnd(text[at]))
            {
                Step();
            }

            return text.Substring(start, at - start);
        }

        /// <summary>
        /// Takes what stands in quotes, without them; both are on one line.
        /// </summary>
        /// <returns>False when no quote comes next.</returns>
        /// <exception cref="InvalidDataException">The second quote is missing.</exception>
        public bool TryTakeQuoted(out string quoted)
        {
            quoted = null;
            if (!TryTake('"'))
            {
                return false;
            }

            quoted = TakeUntil(letter => letter == '"' || letter == LINE_END);
            if (!TryTake('"'))
            {
                throw Broken("a quote has no end");
            }

            return true;
        }

        /// <summary>What to throw when the file is not as it has to be at this place.</summary>
        public InvalidDataException Broken(string what) => new InvalidDataException($"line {Line}: {what}.");

        private void Step()
        {
            if (text[at] == LINE_END)
            {
                Line++;
            }

            at++;
        }

        private static bool IsBlankInLine(char letter) => letter == ' ' || letter == '\t' || letter == '\r';

        private static bool IsDigit(char letter) => letter >= '0' && letter <= '9';
    }
}
