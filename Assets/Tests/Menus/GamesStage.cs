using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Flow;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// The page of the games and the panel of the users with everything around them made up. A game is in progress, he
    /// may save, and nothing is saved yet, unless a test says something else before <see cref="Open"/>.
    /// </summary>
    internal sealed class GamesStage
    {
        public GamesStage()
        {
            Machine = new GamesMachine(Asked);
            Board = new GamesBoard(Machine.MovePointer);
            Desk = new GamesDesk(Board, Asked);
            Settings = new GamesSettings(Asked);
            Flow = new GamesFlow(Asked);
            var texts = new GamesTexts();
            Page = new GamesPage(Painter, Painter, texts, Machine, Settings, Flow, Flow, new GamesPictures());
            Users = new UsersPanel(Painter, Painter, texts, Machine, Settings);
        }

        /// <summary>All that was asked of the parts around, in its order. <see cref="Taken"/> empties it.</summary>
        public List<string> Asked { get; } = new List<string>();

        public GamesPainter Painter { get; } = new GamesPainter();

        public GamesMachine Machine { get; }

        public GamesBoard Board { get; }

        public GamesDesk Desk { get; }

        public GamesSettings Settings { get; }

        public GamesFlow Flow { get; }

        public IMenuPage Page { get; }

        public IMenuPanel Users { get; }

        /// <summary>The list of saved games, or that of the users, whichever is on the board.</summary>
        public PickList List => Board.Controls.OfType<PickList>().Single();

        public EditField Field => Board.Controls.OfType<EditField>().Single();

        /// <summary>The controls that the player sees, by what is written on them: "New User", or "list".</summary>
        public string[] Seen => Board.Controls.Where(one => !one.IsHidden && !one.IsUnseen).Select(NameOf).ToArray();

        public string WithKeys => NameOf(Board.WithKeys);

        /// <summary>The menu opens and shows the page.</summary>
        /// <returns>The stage itself.</returns>
        public GamesStage Open(int item = 0)
        {
            Desk.HasSaved = false;
            Page.Open(Desk);
            Page.Show(item);
            Frame();
            return this;
        }

        /// <summary>The menu opens and shows the panel.</summary>
        /// <returns>The stage itself.</returns>
        public GamesStage OpenUsers()
        {
            Users.Open(Desk);
            Users.Show(0);
            Board.Frame(true);
            Users.Frame();
            return this;
        }

        public void Frame()
        {
            Page.GoOn();
            Board.Frame(true);
            Page.Frame();
        }

        /// <summary>
        /// The player points at one of the columns, 0 for a new game, 1 for the list and 2 for saving, and leaves the
        /// pointer there for a frame.
        /// </summary>
        public Control PointAtColumn(int number)
        {
            Control column = Column(number);
            Board.PointedAt = column.IsHidden || column.IsDim ? null : column;
            Frame();
            Board.PointedAt = null;
            return column;
        }

        /// <summary>The control that lies over a whole column.</summary>
        public Control Column(int number) =>
            Board.Controls.Single(one => one.Height == 220 && one.X == new[] { 208, 351, 494 }[number]);

        public PushButton Button(string text) => Board.Controls.OfType<PushButton>().Single(one => one.Text == text);

        /// <summary>The nine buttons of the slots, from above.</summary>
        public PushButton[] Slots() => Board.Controls.OfType<PushButton>().Where(one => one.Width == 115)
            .OrderBy(one => one.Y).ToArray();

        /// <summary>A key goes down, first for the page and then along the ways, and a frame goes by.</summary>
        /// <returns>What has the keys then, or "out" when neither does anything with the key.</returns>
        public string Press(string key, HeldKeys held = HeldKeys.None)
        {
            bool isUsed = Page.Press(key, held) || Board.Walk(key, held);
            Frame();
            return isUsed ? WithKeys : "out";
        }

        /// <summary>What was asked since the last time, in one line: "sound okay.wav; close".</summary>
        public string Taken()
        {
            string all = string.Join("; ", Asked);
            Asked.Clear();
            return all;
        }

        /// <summary>What lies under the controls, from the back to the front.</summary>
        public string[] Under(IMenuPanel panel) => Paint(panel.PaintUnder);

        public string[] Over(IMenuPanel panel) => Paint(panel.PaintOver);

        private static string NameOf(Control control) => control switch
        {
            null => "nobody",
            PushButton button => button.Text,
            EditField _ => "field",
            _ => "list",
        };

        private string[] Paint(Action<List<Cutout>> paint)
        {
            Painter.Forget();
            var to = new List<Cutout>();
            paint(to);
            return Painter.Read(to);
        }
    }
}
