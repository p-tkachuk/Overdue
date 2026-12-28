using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Menus;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Screens;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// The bench with everything around it made up, and a player who points, clicks and presses keys. There are two
    /// devices. "Big" has one open slot in the first row, two in the second and three in the third; "Small" has one.
    /// </summary>
    internal sealed class BenchStage
    {
        public const float FRAME = 1f / 64f;

        private readonly BenchNotes painter = new BenchNotes();
        private readonly Pointer pointer = new Pointer { Place = NOWHERE };
        private readonly Clock clock = new Clock();
        private Control before;
        private bool isShown;

        public BenchStage()
        {
            Board = new BenchBoard(pointer);
            Desk = new BenchDesk(Board);
            Page = new BenchPage(
                Rules, Rules, new BenchThings(), new BenchTexts(), Machine, pointer, clock, painter);
            Desk.Story.Variables.Set("elementor_active", 1);
            Desk.Story.Bugs.Petals = 5;
            Big = Host("Big", 1, 2, 3);
            Small = Host("Small", 1);
            Pass(100f);
        }

        /// <summary>A place where no control is.</summary>
        public static Vector2 NOWHERE => new Vector2(300f, 20f);

        public BenchRules Rules { get; } = new BenchRules();

        public BenchMachine Machine { get; } = new BenchMachine();

        public BenchBoard Board { get; }

        public BenchDesk Desk { get; }

        public IMenuPage Page { get; }

        public Thing Big { get; }

        public Thing Small { get; }

        public double Now => clock.RealNow;

        public List<string> Painted => painter.Asked;

        public List<Cutout> PaintedTo => painter.To;

        /// <summary>What the page tells the one that paints it.</summary>
        public IBench Bench
        {
            get
            {
                Page.PaintUnder(new List<Cutout>());
                return painter.Bench;
            }
        }

        public EditField Field => (EditField)Board.At(434, 368);

        public PushButton NextArrow => (PushButton)Board.At(613, 368);

        public PushButton PreviousArrow => (PushButton)Board.At(598, 368);

        public PushButton ClearButton => (PushButton)Board.At(434, 431);

        public PushButton Leaf => (PushButton)Board.At(37, 270);

        public PushButton Bin => (PushButton)Board.At(5, 270);

        /// <summary>What is said, and what was heard since the last time: "PickedUp(Ant). 2 | okay".</summary>
        public string Told => $"{Desk.Notice} | {Machine.Heard()}";

        /// <summary>Who is carried and who is chosen, by name and number of nodes: "Ant 3, Ant 3".</summary>
        public string InHand => $"{Say(Bench.Carried)}, {Say(Bench.Chosen)}";

        public Thing Host(string name, params int[] open)
        {
            var device = new Thing(name);
            Rules.Make(device, open);
            return device;
        }

        /// <summary>Puts a bug in the box, behind the others of its kind.</summary>
        public BoxedBug Add(int kind, Nodes nodes)
        {
            var bug = new BoxedBug(new Bug(kind, nodes));
            Desk.Story.Bugs.Of(kind).Add(bug);
            return bug;
        }

        /// <summary>The same, and it sits in a device from the start.</summary>
        public BoxedBug Add(int kind, Nodes nodes, Thing device, Seat seat)
        {
            BoxedBug bug = Add(kind, nodes);
            Rules.Seat(device, seat, bug);
            return bug;
        }

        /// <summary>The menu opens and shows the page.</summary>
        /// <returns>The stage itself.</returns>
        public BenchStage Open()
        {
            Page.Open(Desk);
            Show();
            Frame();
            return this;
        }

        public void Show()
        {
            isShown = true;
            Page.Show(0);
        }

        /// <summary>Another page is shown, or the menu closes.</summary>
        public void Hide()
        {
            isShown = false;
            Page.Hide();
        }

        /// <summary>
        /// One frame, as the frame of the menus has it: what is newly pointed at gets the keys, and a field keeps them
        /// when he points at nothing.
        /// </summary>
        public void Frame(float seconds = FRAME)
        {
            Pass(seconds);
            Board.Frame(true);
            Control now = Board.PointedAt;
            if (now != before && !(now == null && before is EditField) && now?.IsDim != true)
            {
                Board.WithKeys = now;
            }

            before = now;
            if (isShown)
            {
                Page.Frame();
            }
        }

        /// <summary>Time passes, and the game stands still, as it does while a menu is open.</summary>
        public void Pass(float seconds) => clock.Advance(seconds, true, true);

        public Control ControlAt(BenchSpot place)
        {
            Vector2 corner = Bench.CornerOf(place);
            return Board.At((int)corner.X, (int)corner.Y);
        }

        public string HelpAt(BenchSpot place) => ControlAt(place).Help;

        public void PointAt(Vector2 place)
        {
            pointer.Place = place;
            Frame();
        }

        public void PointAt(Control control) =>
            PointAt(new Vector2(control.X + control.Width / 2, control.Y + control.Height / 2));

        public void PointAt(BenchSpot place) => PointAt(ControlAt(place));

        /// <summary>He moves the pointer by a few pixels.</summary>
        public void Move(int right) => PointAt(pointer.Place + new Vector2(right, 0f));

        public void Press(int button = 1)
        {
            pointer.Buttons = button;
            Frame();
        }

        /// <summary>He comes to a place and presses the button in the same frame.</summary>
        public void PressAt(BenchSpot place)
        {
            Control control = ControlAt(place);
            pointer.Place = new Vector2(control.X + control.Width / 2, control.Y + control.Height / 2);
            Press();
        }

        public void LetGo()
        {
            pointer.Buttons = 0;
            Frame();
        }

        /// <summary>He comes to a place and lets the button go in the same frame.</summary>
        public void LetGoAt(BenchSpot place)
        {
            Control control = ControlAt(place);
            pointer.Place = new Vector2(control.X + control.Width / 2, control.Y + control.Height / 2);
            LetGo();
        }

        public void Click(Control control)
        {
            PointAt(control);
            Press();
            LetGo();
        }

        public void Click(BenchSpot place) => Click(ControlAt(place));

        /// <summary>He points at a place and drags what is there to another.</summary>
        public void Drag(BenchSpot from, BenchSpot to)
        {
            PointAt(from);
            Press();
            PointAt(to);
            LetGo();
        }

        /// <summary>He presses a key: the control with the keys has it, or the page.</summary>
        /// <returns>Whether one of them has taken it.</returns>
        public bool Key(string key, HeldKeys held = HeldKeys.None)
        {
            bool isTaken = Board.Offer(key, held) || Page.Press(key, held);
            Frame();
            return isTaken;
        }

        /// <summary>He takes a bug from the box: pointing at it chooses it, and a click picks it up.</summary>
        public void Take(BoxedBug bug)
        {
            Click(PlaceOf(bug));
            Machine.Heard();
        }

        public BenchSpot PlaceOf(BoxedBug bug) =>
            BenchSpot.InBox(bug.Bug.Kind, Desk.Story.Bugs.Of(bug.Bug.Kind).IndexOf(bug));

        private string Say(BoxedBug bug) =>
            bug == null ? "none" : $"{Rules.Kinds[bug.Bug.Kind].Name} {bug.Bug.Count}";
    }
}
