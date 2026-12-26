using Overdue.Painting;

namespace Overdue.Dialogs
{
    /// <summary>What a button of a dialog does: it sets a variable and runs an entry.</summary>
    internal sealed class ButtonDeed
    {
        // What a variable is set to when the button has no value for it.
        private const int WHEN_CLICKED = 0;
        private const int WHEN_LET_GO = 3;

        private readonly IDialogsRun dialogs;

        /// <summary>Has the button do it from now on.</summary>
        public ButtonDeed(PushButton button, IDialogsRun dialogs)
        {
            this.dialogs = dialogs;
            button.Clicked = Click;
            button.Released = LetGo;
        }

        /// <summary>The entry that it runs, such as "12:0100"; null or empty for none.</summary>
        public string Entry { get; set; }

        /// <summary>The name of the variable that it sets; null or empty for none.</summary>
        public string Variable { get; set; }

        /// <summary>
        /// What it sets the variable to: a number, or the name of another variable, which counts as it is at the click.
        /// Null or empty for none: then the variable tells whether the button is down.
        /// </summary>
        public string Value { get; set; }

        private bool HasVariable => !string.IsNullOrEmpty(Variable);

        private bool HasValue => !string.IsNullOrEmpty(Value);

        private void Click()
        {
            if (HasVariable)
            {
                dialogs.Set(Variable, HasValue ? dialogs.Number(Value) : WHEN_CLICKED);
            }

            RunEntry();
        }

        // Without a variable the entry runs a second time.
        private void LetGo()
        {
            if (HasVariable && HasValue)
            {
                return;
            }

            if (HasVariable)
            {
                dialogs.Set(Variable, WHEN_LET_GO);
            }

            RunEntry();
        }

        private void RunEntry()
        {
            if (!string.IsNullOrEmpty(Entry))
            {
                dialogs.Run(Entry);
            }
        }
    }
}
