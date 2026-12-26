using System;
using Overdue.Basics;
using Overdue.Files;
using Overdue.Painting;

namespace Overdue.Dialogs
{
    /// <summary>Sets the properties of controls as the lines of dialogs name them.</summary>
    internal sealed class ControlProperties
    {
        private const string YES = "true";

        private readonly IControlBoard board;
        private readonly IGameFiles files;

        public ControlProperties(IControlBoard board, IGameFiles files)
        {
            this.board = board;
            this.files = files;
        }

        /// <summary>Sets one. A word that names none for this kind of control does nothing.</summary>
        /// <param name="isNew">Whether the line makes the control, and does not change one.</param>
        public void Set(IDialogsRun dialogs, MadeControl made, in ControlWord word, bool isNew)
        {
            Control control = made.Control;
            switch (word.Name)
            {
                case "width":
                    control.Width = NumberOf(dialogs, word.Value);
                    break;
                case "height":
                    control.Height = NumberOf(dialogs, word.Value);
                    break;
                case "font":
                    control.Font = word.Value;
                    break;
                case "nodrawflag":
                    control.IsUnseen = IsYes(word.Value);
                    break;
                case "dimflag":
                    control.IsDim = IsYes(word.Value);
                    break;
                case "holdfocusflag":
                    control.NeverHasKeys = !IsYes(word.Value);
                    break;
                case "setfocus":
                    board.WithKeys = IsYes(word.Value) ? control : null;
                    break;
                default:
                    SetOfKind(dialogs, made, word, isNew);
                    break;
            }
        }

        private void SetOfKind(IDialogsRun dialogs, MadeControl made, in ControlWord word, bool isNew)
        {
            switch (made.Control)
            {
                case PushButton button:
                    SetOfButton(dialogs, button, made.Deed, word, isNew);
                    break;
                case TextBox box:
                    SetOfBox(dialogs, box, word);
                    break;
                case ProgressBar bar when word.Name == "current":
                    bar.Percent = NumberOf(dialogs, word.Value);
                    break;
            }
        }

        private static void SetOfButton(
            IDialogsRun dialogs, PushButton button, ButtonDeed deed, in ControlWord word, bool isNew)
        {
            switch (word.Name)
            {
                case "message":
                    button.Text = isNew ? TextOf(dialogs, word.Value) : word.Value;
                    break;
                case "normal":
                    button.Picture = GamePath.Of(word.Value);
                    break;
                case "bright":
                    button.BrightPicture = GamePath.Of(word.Value);
                    break;
                case "depressed":
                    button.PressedPicture = GamePath.Of(word.Value);
                    break;
                case "sequence":
                    deed.Entry = word.Value;
                    break;
                case "gamevar":
                    deed.Variable = word.Value;
                    break;
                case "returnvalue":
                    deed.Value = word.Value;
                    break;
            }
        }

        private void SetOfBox(IDialogsRun dialogs, TextBox box, in ControlWord word)
        {
            switch (word.Name)
            {
                case "line_height":
                    box.LineHeight = NumberOf(dialogs, word.Value);
                    break;
                case "border":
                    // Also with "true".
                    box.HasFrame = false;
                    break;
                case "addline":
                    board.Write(box, word.Value);
                    break;
                case "addfile":
                    WriteFile(box, GamePath.Of(TextOf(dialogs, word.Value)));
                    break;
            }
        }

        // The last character of a file is no part of its text.
        private void WriteFile(TextBox box, string path)
        {
            if (path.Length > 0 && files.TryRead(path, out byte[] file) && file.Length > 0)
            {
                board.Write(box, GameText.ENCODING.GetString(file, 0, file.Length - 1));
            }
        }

        // The text of that name, or the value itself.
        private static string TextOf(IDialogsRun dialogs, string value) =>
            Names.IsOfText(value) ? dialogs.Text(value) : value;

        private static int NumberOf(IDialogsRun dialogs, string value) => Whole.Of(dialogs.Number(value));

        private static bool IsYes(string value) => string.Equals(value, YES, StringComparison.OrdinalIgnoreCase);
    }
}
