using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>
    /// A line of a script file: a word and its fields, read one after the other. Empty fields are not there.
    /// </summary>
    internal sealed class ScriptLine
    {
        private const char SEPARATOR = ':';

        private static readonly char[] BLANKS = { ' ', '\t' };

        private readonly string text;
        private int position;

        public ScriptLine(string text)
        {
            this.text = text.TrimStart(BLANKS);
            Word = NextText().TrimEnd(BLANKS);
        }

        /// <summary>What the line is about; empty for an empty line.</summary>
        public string Word { get; }

        /// <summary>The next field; empty when there are no more.</summary>
        public string NextText()
        {
            PassEmptyFields();
            int start = position;
            while (position < text.Length && text[position] != SEPARATOR)
            {
                position++;
            }

            return text.Substring(start, position - start);
        }

        public int NextWhole() => NumberText.Whole(NextText());

        public float NextReal() => (float)NumberText.Real(NextText());

        public int NextTicks() => Ticks.Of(NumberText.Real(NextText()));

        public long NextFlags() => NumberText.Hexadecimal(NextText());

        public Vector3 NextVector() => NumberText.Vector(NextText());

        /// <summary>All from the next field on, as it is.</summary>
        public string Rest()
        {
            PassEmptyFields();
            return text.Substring(position);
        }

        /// <summary>Goes to where the next field begins, past the separators before it.</summary>
        private void PassEmptyFields()
        {
            while (position < text.Length && text[position] == SEPARATOR)
            {
                position++;
            }
        }
    }
}
