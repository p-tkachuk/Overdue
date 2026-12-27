using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>
    /// One of the high columns with what the player works it by: a button over all of it, which nobody sees, and the
    /// list in it.
    /// </summary>
    internal sealed class ModColumn
    {
        private const int TOP = 30, WIDTH = 120, HEIGHT = 220;

        /// <param name="picture">What <see cref="PanelColumn.Picture"/> says.</param>
        /// <param name="emptyHelp">What the line of help says of it while it is empty.</param>
        /// <param name="list">Null for a column that is always empty.</param>
        public ModColumn(int left, string name, int picture, string emptyHelp, PickList list)
        {
            EmptyHelp = emptyHelp;
            List = list;
            Panel = new PanelColumn
            {
                From = new Vector2(left, TOP),
                Size = new Vector2(WIDTH, HEIGHT),
                Name = name,
                Picture = picture,
            };
            Button = new PushButton(left, TOP)
            {
                Width = WIDTH,
                Height = HEIGHT,
                IsUnseen = true,
                NeverHasKeys = true,
            };
            Fill(Enumerable.Empty<string>());
            IsChosen = false;
        }

        public PanelColumn Panel { get; }

        public PushButton Button { get; }

        public PickList List { get; }

        public bool IsEmpty => List == null || List.Rows.Count == 0;

        /// <summary>What the player is told when he wants it and it is empty.</summary>
        public string EmptyHelp { get; }

        /// <summary>
        /// Whether its list can be seen and used. Else the list is only waiting: it is not seen and the pointer passes
        /// it by, but it can get the keys.
        /// </summary>
        public bool IsChosen
        {
            get => Panel.IsChosen;
            set
            {
                Panel.IsChosen = Button.IsHidden = value;
                if (List != null)
                {
                    List.IsUnseen = List.IsDim = !value;
                }
            }
        }

        /// <summary>Gives its list new rows, of which none is chosen.</summary>
        public void Fill(IEnumerable<string> rows)
        {
            if (List != null)
            {
                List.Rows.Clear();
                List.Rows.AddRange(rows.Select(row => new ListRow(row)));
                List.Chosen = -1;
                List.Top = 0;
            }

            Panel.IsDim = IsEmpty;
            Button.Help = IsEmpty ? EmptyHelp : null;
        }
    }
}
