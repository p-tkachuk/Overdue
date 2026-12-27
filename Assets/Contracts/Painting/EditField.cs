using System;

namespace Overdue.Painting
{
    /// <summary>A line of text that the player types.</summary>
    public sealed class EditField : Control
    {
        public EditField(int x, int y)
            : base(x, y)
        {
        }

        /// <summary>
        /// What stands in it, as the player has typed it until now. Whoever gives it another text puts the two numbers
        /// below to 0.
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>The number of the letter that the mark stands at, from 0; behind the last one at the end.</summary>
        public int Mark { get; set; }

        /// <summary>The number of the first letter that is shown, from 0.</summary>
        public int First { get; set; }

        /// <summary>Whether what is typed goes between the letters. Else it replaces them.</summary>
        public bool IsInserting { get; set; }

        /// <summary>How many letters the player can type into it.</summary>
        public int MostLetters { get; set; } = 250;

        /// <summary>
        /// Asked when it loses the keys: the player has typed what he wants. Not when it is hidden or taken off the
        /// board.
        /// </summary>
        public Action Finished { get; set; }
    }
}
