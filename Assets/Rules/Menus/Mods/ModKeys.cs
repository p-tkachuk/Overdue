using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>
    /// The keys that lead from one list of the page to the other, or out of the page. They only do so while one of the
    /// two has the keys.
    /// </summary>
    internal sealed class ModKeys
    {
        private const string TAB = "TAB", LEFT = "LEFTARROW", RIGHT = "RIGHTARROW";

        private readonly ModColumns columns;
        private IMenuDesk desk;

        // Whether a key has led out since the last frame.
        private bool isLeaving;

        public ModKeys(ModColumns columns) => this.columns = columns;

        /// <summary>The menu opens.</summary>
        public void Open(IMenuDesk desk) => this.desk = desk;

        public void Show() => isLeaving = false;

        /// <summary>When he has gone out, no column is chosen any more.</summary>
        public void Frame()
        {
            if (isLeaving && columns.Of(desk.Board.WithKeys) == null)
            {
                columns.Choose(null);
            }

            isLeaving = false;
        }

        /// <returns>Whether the key is for the page.</returns>
        public bool Press(string key, HeldKeys held)
        {
            ModColumn from = columns.Of(desk.Board.WithKeys);
            if (from == null || (key != TAB && key != LEFT && key != RIGHT))
            {
                return false;
            }

            ModColumn other = from == columns.Games ? columns.Scenes : columns.Games;
            bool isBack = key == TAB && held.HasFlag(HeldKeys.Shift);
            if (other.IsEmpty ? key == TAB : isBack && from == columns.Games)
            {
                isLeaving = true;
                return desk.GoToNextBar();
            }

            if (!other.IsEmpty)
            {
                columns.Choose(other);
                desk.Board.GoTo(other.List);
            }

            return true;
        }
    }
}
