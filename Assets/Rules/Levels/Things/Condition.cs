using System;
using Overdue.Basics;

namespace Overdue.Levels
{
    /// <summary>
    /// A condition that a map writes about a thing, such as "(met_clerk==1)&amp;&amp;(!late)". It is worked out while
    /// it is read, from the weakest sign to the strongest: ||, &amp;&amp;, the comparisons, and !.
    /// </summary>
    internal sealed class Condition
    {
        // Brackets within brackets: far more than any map has, and few enough for the stack.
        private const int DEEPEST = 100;

        private const double HALF = 0.5;

        private readonly string text;
        private readonly Func<string, float> variable;
        private int at;
        private int depth;

        // Set where it cannot be read. Nothing more is read then.
        private bool isBroken;

        private Condition(string text, Func<string, float> variable)
        {
            this.text = text;
            this.variable = variable;
        }

        /// <summary>Whether it gives anything but 0. One that cannot be read to its end is not met.</summary>
        /// <param name="variable">Gives the number of a variable of the dialogs; null when all are 0.</param>
        public static bool IsMet(string text, Func<string, float> variable)
        {
            var condition = new Condition(text, variable);
            double value = condition.ReadAny();
            condition.SkipBlanks();
            return !condition.isBroken && condition.at == text.Length && value != 0;
        }

        private static double ToNumber(bool isSo) => isSo ? 1 : 0;

        private double ReadAny()
        {
            double value = ReadAll();
            while (Take("||"))
            {
                double other = ReadAll();
                value = ToNumber(value != 0 || other != 0);
            }

            return value;
        }

        private double ReadAll()
        {
            double value = ReadComparison();
            while (Take("&&"))
            {
                double other = ReadComparison();
                value = ToNumber(value != 0 && other != 0);
            }

            return value;
        }

        private double ReadComparison()
        {
            double value = ReadValue();
            if (Take("=="))
            {
                return ToNumber(value == ReadValue());
            }

            if (Take("!="))
            {
                return ToNumber(value != ReadValue());
            }

            if (Take("<"))
            {
                return ToNumber(value < ReadValue());
            }

            return Take(">") ? ToNumber(value > ReadValue()) : value;
        }

        private double ReadValue()
        {
            if (Take("!"))
            {
                return ToNumber((Take("(") ? ReadBracket() : ReadVariable(ReadWord())) == 0);
            }

            if (Take("("))
            {
                return ReadBracket();
            }

            string word = ReadWord();
            return IsNumber(word) ? LeadingNumber.Of(word) : ReadVariable(word);
        }

        // Behind its opening sign.
        private double ReadBracket()
        {
            if (depth == DEEPEST)
            {
                isBroken = true;
                return 0;
            }

            depth++;
            double value = ReadAny();
            depth--;
            isBroken |= !Take(")");
            return value;
        }

        private double ReadVariable(string name)
        {
            if (name.Length == 0 || IsNumber(name))
            {
                isBroken = true;
                return 0;
            }

            return variable == null ? 0 : Math.Floor(variable(name) + HALF);
        }

        private static bool IsNumber(string word)
        {
            foreach (char letter in word)
            {
                if (letter < '0' || letter > '9')
                {
                    return false;
                }
            }

            return word.Length > 0;
        }

        // Letters, digits and _; empty when something else comes next.
        private string ReadWord()
        {
            SkipBlanks();
            int start = at;
            while (!isBroken && at < text.Length && (char.IsLetterOrDigit(text[at]) || text[at] == '_'))
            {
                at++;
            }

            return text.Substring(start, at - start);
        }

        // Goes past a sign if it comes next.
        private bool Take(string sign)
        {
            SkipBlanks();
            bool isNext = !isBroken && string.CompareOrdinal(text, at, sign, 0, sign.Length) == 0;
            if (isNext)
            {
                at += sign.Length;
            }

            return isNext;
        }

        private void SkipBlanks()
        {
            while (at < text.Length && char.IsWhiteSpace(text[at]))
            {
                at++;
            }
        }
    }
}
