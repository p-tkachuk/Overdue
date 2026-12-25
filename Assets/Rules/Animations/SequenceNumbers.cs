using System;
using System.Collections.Generic;
using System.Threading;
using Overdue.Files;

namespace Overdue.Animations
{
    /// <summary>
    /// The numbers that scripts and saves have for what is done in a sequence. May be asked from any thread.
    /// </summary>
    internal sealed class SequenceNumbers
    {
        private const string TEXT = "SequenceGroup";
        private const int FIRST_NUMBER = 1;

        // How the names begin, such as "walk_", in the order of their numbers. Read when first needed.
        private readonly Lazy<IReadOnlyList<string>> beginnings;

        public SequenceNumbers(IGameTexts texts)
        {
            beginnings = new Lazy<IReadOnlyList<string>>(
                () => Read(texts), LazyThreadSafetyMode.ExecutionAndPublication);
        }

        /// <returns>Null for a number that stands for nothing.</returns>
        public string NameOf(int number, char letter)
        {
            int index = number - FIRST_NUMBER;
            return index >= 0 && index < beginnings.Value.Count ? beginnings.Value[index] + letter : null;
        }

        /// <returns>0 for a name that has no number.</returns>
        public int NumberOf(string sequence)
        {
            int number = 0;
            int longest = 0;
            for (int index = 0; sequence != null && index < beginnings.Value.Count; index++)
            {
                string beginning = beginnings.Value[index];
                if (beginning.Length > longest && sequence.StartsWith(beginning, StringComparison.OrdinalIgnoreCase))
                {
                    number = index + FIRST_NUMBER;
                    longest = beginning.Length;
                }
            }

            return number;
        }

        private static IReadOnlyList<string> Read(IGameTexts texts)
        {
            var read = new List<string>();
            for (int number = FIRST_NUMBER; texts.HasText(TEXT + number); number++)
            {
                read.Add(texts.Text(TEXT + number));
            }

            return read;
        }
    }
}
