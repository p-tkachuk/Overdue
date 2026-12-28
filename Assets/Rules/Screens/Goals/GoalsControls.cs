using System.Collections.Generic;
using System.Linq;
using Overdue.Painting;

namespace Overdue.Screens
{
    /// <summary>The four controls of the page of the goals, as they are when the menu opens.</summary>
    internal sealed class GoalsControls
    {
        private const string BOX_FONT = "_anoxthin", LIST_FONT = "_anox10";

        private const int BOX_LEFT = 220, BOX_WIDTH = 410, LINE_HEIGHT = 17, MARGIN = 34;
        private const int QUESTS_TOP = 50, QUESTS_HEIGHT = 187;
        private const int INFORMATION_TOP = 280, INFORMATION_HEIGHT = 153;

        private const int LIST_LEFT = 56, LIST_TOP = 254, LIST_WIDTH = 140, LIST_HEIGHT = 169, ROW_HEIGHT = 13;

        private const int BUTTON_LEFT = 218, BUTTON_TOP = 34, BUTTON_SIZE = 16;

        // In the order in which the board gets them. Where two of them touch, the first one gets the pointer.
        private readonly Control[] all;

        /// <param name="helpOfAreas">What the line of help says of the list.</param>
        /// <param name="areas">What stands in the list. The first one is chosen.</param>
        public GoalsControls(string helpOfAreas, IEnumerable<string> areas)
        {
            Quests = MakeBox(QUESTS_TOP, QUESTS_HEIGHT);
            Information = MakeBox(INFORMATION_TOP, INFORMATION_HEIGHT);
            Areas = new ListBox(LIST_LEFT, LIST_TOP)
            {
                Width = LIST_WIDTH, Height = LIST_HEIGHT, RowHeight = ROW_HEIGHT, Font = LIST_FONT,
                TextColor = PageLook.CYAN, Help = helpOfAreas, Chosen = 0,
            };
            Areas.Rows.AddRange(areas.Select(name => new ListRow(name)));
            Button = new PushButton(BUTTON_LEFT, BUTTON_TOP) { Width = BUTTON_SIZE, Height = BUTTON_SIZE };

            all = new Control[] { Quests, Information, Areas, Button };
            Lead(Areas, Button, Quests, Information);
        }

        public TextBox Quests { get; }

        public TextBox Information { get; }

        public ListBox Areas { get; }

        /// <summary>It lists the parts of the goals or leaves them out.</summary>
        public PushButton Button { get; }

        public void AddTo(IControlBoard board)
        {
            foreach (Control control in all)
            {
                board.Add(control);
            }
        }

        public void RemoveFrom(IControlBoard board)
        {
            foreach (Control control in all)
            {
                board.Remove(control);
            }
        }

        /// <summary>Has Tab lead from one to the next, and with Shift back.</summary>
        private static void Lead(params Control[] way)
        {
            for (int at = 0; at < way.Length; at++)
            {
                way[at].Ways = new Ways
                {
                    Before = at > 0 ? way[at - 1] : null,
                    Next = at + 1 < way.Length ? way[at + 1] : null,
                };
            }
        }

        private static TextBox MakeBox(int top, int height) => new TextBox(BOX_LEFT, top)
        {
            Width = BOX_WIDTH, Height = height, Font = BOX_FONT, TextColor = PageLook.CYAN, HasFrame = false,
            HasHangingLines = true, LineHeight = LINE_HEIGHT, Margin = MARGIN,
        };
    }
}
