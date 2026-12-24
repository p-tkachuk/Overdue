using System.Collections.Generic;
using System.Linq;

namespace Overdue.Settings
{
    /// <summary>One line of the console, divided into words.</summary>
    internal sealed class Line
    {
        /// <summary>Stands for the key of a line that no key has sent.</summary>
        public const int NO_KEY = -1;

        private readonly IReadOnlyList<string> words;

        /// <param name="words">At least one.</param>
        /// <param name="key">The number of the key that has sent it, if it has to know that.</param>
        public Line(IReadOnlyList<string> words, int key)
        {
            this.words = words;
            Key = key;
        }

        /// <summary>The first word, which says what to do.</summary>
        public string Name => words[0];

        public int Key { get; }

        /// <summary>How many words are behind the name.</summary>
        public int Count => words.Count - 1;

        /// <summary>A word behind the name; empty when there is none.</summary>
        public string Text(int index) => index >= 0 && index < Count ? words[index + 1] : string.Empty;

        /// <summary>The words behind the name from one of them on, with a space between them.</summary>
        public string TextFrom(int index) => string.Join(" ", words.Skip(index + 1));
    }
}
