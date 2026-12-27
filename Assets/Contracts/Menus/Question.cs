using System;
using System.Collections.Generic;

namespace Overdue.Menus
{
    /// <summary>
    /// What a page of the menus asks the player. Made by the page, shown by the frame; see <see cref="IMenuDesk.Ask"/>.
    /// </summary>
    public sealed class Question
    {
        /// <param name="title">What stands above the text; null for nothing.</param>
        /// <param name="help">What the line of help says while he points at no answer; null for nothing.</param>
        /// <param name="answers">Two or three, from the left. Escape is the second one.</param>
        public Question(string title, string text, string help, params Answer[] answers)
        {
            Title = title;
            Text = text;
            Help = help;
            Answers = answers;
        }

        public string Title { get; }

        public string Text { get; }

        public string Help { get; }

        public IReadOnlyList<Answer> Answers { get; }
    }

    /// <summary>One of the buttons under a question.</summary>
    public sealed class Answer
    {
        /// <param name="chosen">Called when the player has chosen it and the box has gone; null for nothing.</param>
        public Answer(string name, string help, Action chosen)
        {
            Name = name;
            Help = help;
            Chosen = chosen;
        }

        public string Name { get; }

        public string Help { get; }

        public Action Chosen { get; }
    }
}
