using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>
    /// What the player points at in an open menu. It gets the keys, and the line of help tells of it.
    /// </summary>
    internal sealed class MenuPointing
    {
        private const string ANOTHER = "movesel3";

        private readonly MenuTools tools;
        private readonly QuestionBox box;

        // What he pointed at when this was looked at last; null for nothing.
        private Control before;

        // The last thing that he pointed at, and the last one that was not the question itself.
        private Control last;
        private Control lastControl;

        // What the line of help tells of; null for nothing.
        private Control told;

        public MenuPointing(MenuTools tools, QuestionBox box)
        {
            this.tools = tools;
            this.box = box;
        }

        public string Help => told?.Help;

        // A board points at nothing while the pointer is not for it.
        private Control PointedAt =>
            box.HasAnswers ? tools.QuestionBoard.PointedAt ?? box.Itself : tools.Board.PointedAt;

        /// <summary>
        /// Has the line of help tell of what he pointed at when this was looked at last, or of nothing. While a key is
        /// wanted nobody looks, and it stays the button that he has clicked.
        /// </summary>
        public void TellAnew() => told = before;

        public void Look()
        {
            Control now = PointedAt;
            bool isNew = now != before;
            before = now;
            if (now == null)
            {
                TakeKeys();
                return;
            }

            if (now != box.Itself)
            {
                lastControl = now;
                if (isNew && CanHaveKeys(now))
                {
                    (box.HasAnswers ? tools.QuestionBoard : tools.Board).WithKeys = now;
                }
            }

            if (now != last)
            {
                (last, told) = (now, now);
                tools.Play(ANOTHER);
            }
        }

        // Whoever has them keeps them otherwise: a click may just have made it dim and given them to another one.
        private static bool CanHaveKeys(Control control) =>
            !control.NeverHasKeys && !control.IsDim && !control.IsHidden;

        // From a field that he pointed at he may go on typing.
        private void TakeKeys()
        {
            if (!box.IsThere && !(lastControl is EditField))
            {
                tools.Board.WithKeys = null;
            }
        }
    }
}
