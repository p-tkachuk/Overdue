using Overdue.Painting;

namespace Overdue.Dialogs
{
    /// <summary>A control that a dialog has made.</summary>
    internal sealed class MadeControl
    {
        private MadeControl(Control control, ButtonDeed deed = null)
        {
            Control = control;
            Deed = deed;
        }

        public Control Control { get; }

        /// <summary>What it does when the player presses it; null for one that is no button.</summary>
        public ButtonDeed Deed { get; }

        /// <param name="kind">As the line of the dialog names it.</param>
        /// <param name="dialogs">Those whose control it is.</param>
        /// <returns>Null for a kind that there is not.</returns>
        public static MadeControl Of(string kind, int x, int y, IDialogsRun dialogs)
        {
            switch (kind)
            {
                case "push":
                    var button = new PushButton(x, y);
                    return new MadeControl(button, new ButtonDeed(button, dialogs));
                case "textbox":
                    return new MadeControl(new TextBox(x, y));
                case "progress":
                    return new MadeControl(new ProgressBar(x, y));
                default:
                    return null;
            }
        }
    }
}
