using System.Linq;
using System.Numerics;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Screens;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// The page with everything around it made up, and a frame of the menus as small as can be. Rho leads the party,
    /// Boots is in it, Paco is not and has a record; nobody else is there.
    /// </summary>
    internal sealed class KitStage
    {
        private readonly Pointer pointer = new Pointer { Place = new Vector2(20f, 20f) };

        public KitStage()
        {
            Desk = new KitDesk(new KitBoard(pointer));
            Page = new PartyPage(
                Painter, Painter, Painter, Rules, Rules, Rules, Rules, new KitTexts(), Machine, Machine);
            foreach ((string name, string values) in new[]
            {
                ("Pie", "type=item desc=Round effect=1 use=now"), ("Song", "type=item desc=Loud use=now entry=7:1"),
                ("Tea", "type=item effect=1 use=later"), ("Map", "type=item desc=Flat"),
                ("Stick", "type=weapon desc=Long"), ("Club", "type=weapon for=Paco"),
                ("Cell", "type=shield desc=Full"), ("Hat", "type=aux desc=Tall"), ("Belt", "type=aux"),
                ("Ring", "type=aux desc=Small"), ("Core", "type=mystech desc=Humming worth=3"),
                ("Husk", "type=mystech desc=Silent state=idle"), ("Lamp", "type=mystech desc=Bright fixed=1"),
            })
            {
                Rules.Record(name, values);
            }

            foreach (string name in new[] { "Boots", "Rho" })
            {
                Party.Members.Add(new Member(name));
            }

            Party.Others.Add(new Member("Paco"));
            Party.Leader = Of("Rho");
        }

        public KitPainter Painter { get; } = new KitPainter();

        public KitRules Rules { get; } = new KitRules();

        public KitMachine Machine { get; } = new KitMachine();

        public KitDesk Desk { get; }

        public IMenuPage Page { get; }

        public KitBoard Board => Desk.Board;

        public Party Party => Desk.Story.Party;

        public Vector2 PointerAt => pointer.Place;

        public PickList Things => (PickList)(Board.At(355, 40) ?? Board.At(355, 160));

        /// <summary>The list for a slot; null while it is not there.</summary>
        public PickList Choice => (PickList)Board.At(56, 270);

        public TextBox Description => (TextBox)Board.At(61, 305);

        /// <summary>The lines of the description: "Tall"; empty for none.</summary>
        public string Described => string.Join("/", Description.Lines);

        /// <summary>What was changed, in its order: "sort, on Rho Hat".</summary>
        public string Done => string.Join(", ", Rules.Done);

        public PushButton Inventory => (PushButton)Board.At(105, 210);

        public PushButton Gear => (PushButton)Board.At(105, 226);

        public PushButton Best => (PushButton)Board.At(234, 271);

        public PushButton AllOff => (PushButton)Board.At(137, 271);

        public Member Of(string name) => Party.Find(name);

        public PushButton Slot(int number) => (PushButton)Board.At(66, 290 + 25 * number);

        /// <summary>The hexagon of somebody.</summary>
        public PushButton Hexagon(string name)
        {
            (int x, int y) = name switch
            {
                "Boots" => (194, 43),
                "Stiletto" => (258, 43),
                "Rho" => (162, 91),
                "Grumpos" => (226, 91),
                "Democratus" => (290, 91),
                "PAL" => (194, 139),
                "Paco" => (258, 139),
                _ => (226, 183),
            };
            return (PushButton)Board.At(x, y);
        }

        /// <summary>The party carries this: "Pie 2, Hat".</summary>
        /// <returns>The stage itself, as from all that follow.</returns>
        public KitStage Carry(string things)
        {
            foreach (string[] one in things.Split(", ").Select(thing => thing.Split(' ')))
            {
                Party.Things.Add(new Thing(one[0], one.Length > 1 ? int.Parse(one[1]) : 1));
            }

            return this;
        }

        /// <summary>Somebody wears this, in this order: "Hat Belt".</summary>
        public KitStage Wear(string name, string things)
        {
            foreach (string thing in things.Split(' '))
            {
                Of(name).Worn.Add(new Thing(thing));
            }

            return this;
        }

        /// <summary>Opens the menu and shows the page, and forgets what was heard and done at that.</summary>
        /// <param name="chosen">Whose hexagon is chosen then; null for the party's.</param>
        /// <param name="isGear">Whether it shows the gear.</param>
        public KitStage Begin(string chosen = null, bool isGear = false)
        {
            Page.Open(Desk);
            Page.Show(isGear ? 1 : 0);
            if (chosen != null)
            {
                Hexagon(chosen).Clicked();
            }

            Machine.Heard();
            Rules.Done.Clear();
            return this;
        }

        /// <summary>One frame, with the button of the mouse down or up.</summary>
        public void Frame(int buttons = 0)
        {
            pointer.Buttons = buttons;
            Board.Frame(true);
            Page.Frame();
        }

        /// <summary>He points somewhere and presses the left button. It goes up again in the next frame.</summary>
        public void Click(int x, int y)
        {
            pointer.Place = new Vector2(x, y);
            Press("MOUSE1");
            Frame(1);
            Frame();
        }

        /// <summary>
        /// A key goes down: for the control with the keys, else for the page, else it leads along the ways.
        /// </summary>
        /// <returns>Whether anybody had a use for it.</returns>
        public bool Press(string key, HeldKeys held = HeldKeys.None) =>
            Board.Offer(key, held) || Page.Press(key, held) || Board.Walk(key, held);

        /// <summary>Chooses a row, as the pointer does.</summary>
        public void ComeTo(PickList list, int row)
        {
            list.Chosen = row;
            list.HasChosen();
        }

        public void Start(PickList list, int row)
        {
            list.Chosen = row;
            list.Started();
        }

        /// <summary>The rows of a list, as "2|Pie", with "!" before a dim one.</summary>
        public static string RowsOf(PickList list) => string.Join(
            " ", list.Rows.Select(row => (row.IsDim ? "!" : string.Empty) + string.Join("|", row.Cells)));

        public string[] Under() => Painter.Read(Page.PaintUnder);
    }
}
