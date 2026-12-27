using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>
    /// Who has the keys, or had them last. So the player goes on from there when he has moved the pointer away.
    /// </summary>
    internal sealed class OptionFocus
    {
        private readonly IControlBoard board;

        /// <summary>A menu opens: nobody has had them yet.</summary>
        public OptionFocus(IControlBoard board) => this.board = board;

        /// <summary>The control that has them, or had them when this looked last; null for none.</summary>
        public Control Last { get; private set; }

        /// <summary>Looks who has them now.</summary>
        public void Look() => Last = board.WithKeys ?? Last;

        /// <summary>Gives them to a control, and leaves the pointer where it is.</summary>
        public void Give(Control control) => board.WithKeys = Last = control;

        /// <summary>Gives them to a control, and the pointer goes along.</summary>
        public void GoTo(Control control)
        {
            Last = control;
            board.GoTo(control);
        }
    }
}
