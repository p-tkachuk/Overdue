using System;
using System.Collections.Generic;
using System.IO;

namespace Overdue.Models
{
    /// <summary>A line of a text about a model that says something. It has at least one word.</summary>
    internal sealed class TextLine
    {
        private const char QUOTE = '"';
        private const char COMMENT = '#';

        // These begin the lines about faces that speak.
        private const char FACE = '$';
        private const char FACE_TIMES = '&';

        private static readonly char[] LINE_ENDS = { '\r', '\n' };
        private static readonly char[] BLANKS = { ' ', '\t' };

        private readonly string text;

        private TextLine(string text)
        {
            this.text = text;
            Words = Divide(text);
        }

        public IReadOnlyList<string> Words { get; }

        /// <summary>What the line is about.</summary>
        public string First => Words[0];

        /// <summary>The lines of a text that say something about how a model looks.</summary>
        public static IEnumerable<TextLine> Of(string text)
        {
            foreach (string line in text.Split(LINE_ENDS))
            {
                string content = line.Trim(BLANKS);
                if (content.Length > 0 && content[0] != COMMENT && content[0] != FACE && content[0] != FACE_TIMES)
                {
                    yield return new TextLine(content);
                }
            }
        }

        /// <summary>The only word behind the first one.</summary>
        public string Word()
        {
            Require(1);
            return Words[1];
        }

        /// <summary>The same for a path or the name of a picture.</summary>
        public string Path() => Paths.Clean(Word());

        /// <summary>One of the numbers behind the first word.</summary>
        public float Number(int index) =>
            TextNumbers.TryRead(Words[index], out float number) ? number : throw Damage();

        /// <summary>All that stands behind the first word, without quotes that are around all of it.</summary>
        public string Rest() => Words.Count switch
        {
            1 => throw Damage(),
            2 => Words[1],
            _ => text.Substring(First.Length).Trim(BLANKS),
        };

        /// <summary>Makes sure that so many words stand behind the first one.</summary>
        public void Require(int count)
        {
            if (Words.Count != count + 1)
            {
                throw Damage();
            }
        }

        public InvalidDataException Damage() =>
            new InvalidDataException($"A model's text cannot say \"{text}\" there.");

        private static IReadOnlyList<string> Divide(string text)
        {
            var words = new List<string>();
            int at = 0;
            while (at < text.Length)
            {
                bool isQuoted = text[at] == QUOTE;
                int start = isQuoted ? at + 1 : at;
                int end = isQuoted ? text.IndexOf(QUOTE, start) : text.IndexOfAny(BLANKS, start);
                end = end < 0 ? text.Length : end;
                words.Add(text.Substring(start, end - start));
                at = isQuoted ? end + 1 : end;
                while (at < text.Length && Array.IndexOf(BLANKS, text[at]) >= 0)
                {
                    at++;
                }
            }

            return words;
        }
    }
}
