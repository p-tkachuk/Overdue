using System;

namespace Overdue.Animations
{
    /// <summary>The name of a sequence taken apart: what is done, and the letter for the way it is done.</summary>
    internal readonly struct SequenceName
    {
        private const char BEFORE_LETTER = '_';
        private const char NONE = '\0';

        private readonly string name;

        // How many characters say what is done.
        private readonly int length;

        // None for a name such as "amb", which only says what is done.
        private readonly char letter;

        /// <param name="name">Such as "walk_b"; null is taken for a name that says nothing.</param>
        public SequenceName(string name)
        {
            this.name = name ?? string.Empty;
            int line = this.name.IndexOf(BEFORE_LETTER);
            length = line < 0 ? this.name.Length : line;
            letter = line >= 0 && line + 1 < this.name.Length ? this.name[this.name.Length - 1] : NONE;
        }

        /// <summary>Whether the same is done in both, in capitals or not. Nothing is the same as no name.</summary>
        public bool IsSameDoing(in SequenceName other) =>
            length > 0 && length == other.length
            && string.Compare(name, 0, other.name, 0, length, StringComparison.OrdinalIgnoreCase) == 0;

        /// <summary>Whether both have a letter, and the same one. Here capitals count.</summary>
        public bool HasLetterOf(in SequenceName other) => letter != NONE && letter == other.letter;
    }
}
