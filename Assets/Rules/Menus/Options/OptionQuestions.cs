using System;
using System.Linq;

namespace Overdue.Menus
{
    /// <summary>What the player is asked in a setup. All words are names of texts.</summary>
    internal sealed class OptionQuestions
    {
        private readonly OptionTools tools;

        public OptionQuestions(OptionTools tools) => this.tools = tools;

        /// <summary>What the line of help says of the question whether he accepts, and of its three answers.</summary>
        public string[] Accepting { get; set; }

        /// <summary>The same for giving up what he has changed, with two answers.</summary>
        public string[] Aborting { get; set; }

        /// <summary>The same for taking back all that the game has at first.</summary>
        public string[] Reloading { get; set; }

        public Question Accept(Action agreed, Action cancelled) => Ask("AcceptChanges", Accepting, agreed, cancelled);

        public Question Abort(Action agreed) => Ask("AbortChanges", Aborting, agreed);

        public Question Reload(Action agreed) => Ask("ReloadDefaultValues", Reloading, agreed);

        /// <summary>He is about to leave with changes.</summary>
        /// <param name="closes">Whether the menu closes. Else another page is wanted.</param>
        public Question Leave(bool closes, Action agreed)
        {
            string way = closes ? "UnsavedExit" : "UnsavedPage";
            return Ask(way + "Warning", new[] { way + "Question", way + "YesHelp", way + "NoHelp" }, agreed);
        }

        // With "no" nothing happens. The first help is that of the question itself.
        private Question Ask(string text, string[] help, Action agreed, Action cancelled = null)
        {
            string[] names = { "Yes", "No", "Cancel" };
            Action[] actions = { agreed, null, cancelled };
            Answer[] answers = help.Skip(1).Select(
                (one, at) => new Answer(tools.Text(names[at]), tools.Text(one), actions[at])).ToArray();
            return new Question(null, tools.Text(text), tools.Text(help[0]), answers);
        }
    }
}
