using System;
using System.Collections.Generic;

namespace Overdue.Menus
{
    /// <summary>What makes up one of the two menus, whether it is open or not.</summary>
    internal sealed class MenuKind
    {
        private readonly string[] words;

        /// <param name="pages">In the order of their bars.</param>
        /// <param name="users">The panel beside every page; null for the menu that has none.</param>
        /// <param name="words">What the pages are called on the console.</param>
        public MenuKind(IReadOnlyList<IMenuPage> pages, IMenuPanel users, params string[] words)
        {
            Pages = pages;
            Users = users;
            this.words = words;
        }

        public IReadOnlyList<IMenuPage> Pages { get; }

        public IMenuPanel Users { get; }

        /// <summary>Whether it is the main menu, the only one that there is outside a game.</summary>
        public bool IsMain => Users != null;

        /// <summary>The name of the text on the bar that leads to the other menu.</summary>
        public string OtherText { get; set; }

        public string OtherHelp { get; set; }

        /// <summary>The name of the text on the bar that leads out.</summary>
        public string ExitText { get; set; }

        /// <summary>One frame of what goes on behind its pages.</summary>
        public void GoOn()
        {
            // By their places, as going through them otherwise leaves something behind in every frame.
            for (int index = 0; index < Pages.Count; index++)
            {
                Pages[index].GoOn();
            }
        }

        /// <summary>The number of the page that a word of the console means, from 0; less for none.</summary>
        public int PageOf(string word) =>
            Array.FindIndex(words, one => string.Equals(one, word, StringComparison.OrdinalIgnoreCase));
    }
}
