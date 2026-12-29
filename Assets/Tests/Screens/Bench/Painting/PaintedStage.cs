using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Screens;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A bench whose state the tests set as they like, and the one that paints it. On it is "Harp", with two open slots
    /// in the first row and one in the second. "Lute" is another device. The game's own time stands still.
    /// </summary>
    internal sealed class PaintedStage : IBench
    {
        /// <summary>The numbers that all chance of this stage comes from.</summary>
        public const int SEED = 7;

        private readonly IBenchPainter bench;
        private readonly PaintedKeys keys = new PaintedKeys();
        private readonly Pointer pointer = new Pointer();
        private readonly Clock clock = new Clock();

        public PaintedStage()
        {
            Device = Rules.Make("Harp", Seat.InSlot(0, 0), Seat.InSlot(0, 1), Seat.InSlot(1, 0));
            Lute = Rules.Make("Lute", Seat.InSlot(0, 0));
            clock.Advance(50f, true, true);
            OpenedAt = clock.RealNow;
            bench = new BenchPainter(
                Words, Words, keys, new PaintedTexts(), Rules, Rules, Rules, Rules, pointer, clock, new Dice(SEED));
        }

        public PaintedWords Words { get; } = new PaintedWords();

        public PaintedRules Rules { get; } = new PaintedRules();

        public Thing Lute { get; }

        public Story Story { get; } = new Story();

        public Thing Device { get; }

        public BoxedBug Carried { get; set; }

        public BoxedBug Chosen { get; set; }

        public Seat? Watched { get; set; }

        public BenchSpot? PointedAt { get; set; }

        public Seat? Entered { get; set; }

        public BenchSpot? WithKeys { get; set; }

        public Seat? Filled { get; set; }

        public double FilledAt { get; set; }

        public bool IsFaint { get; set; }

        public double OpenedAt { get; set; }

        public double Now => clock.RealNow;

        /// <summary>What is painted under the controls.</summary>
        public string[] Under => Words.Read(to => bench.PaintUnder(to, this));

        /// <summary>What is painted over them.</summary>
        public string[] Over => Words.Read(to => bench.PaintOver(to, this));

        /// <summary>What is painted of the current bug.</summary>
        public string[] CurrentBug => Under.SkipWhile(line => !line.EndsWith(" CurrentBug")).Skip(1)
            .TakeWhile(line => !line.StartsWith("fill ")).ToArray();

        /// <summary>What is painted of the current function.</summary>
        public string[] CurrentFunction =>
            Under.SkipWhile(line => !line.EndsWith(" CurrentFunction")).Skip(1).ToArray();

        /// <summary>What is painted in the box, and the lines between the nodes.</summary>
        public string[] InBox => Over.TakeWhile(line => !line.StartsWith("fs_bug_host_outline ")).ToArray();

        /// <summary>What is painted of what he carries.</summary>
        public string[] InHand => Over.SkipWhile(line => !line.StartsWith("anox5 ")).Skip(1).ToArray();

        /// <summary>All places are at their real corners, unless this moves them.</summary>
        public Vector2 Moved { get; set; }

        /// <summary>Gives the keys to a control of the board; null for none.</summary>
        public void GiveKeys(Control control) => keys.WithKeys = control;

        /// <summary>Puts a bug in the box, behind the others of its kind.</summary>
        public BoxedBug Add(int kind, Nodes nodes)
        {
            var bug = new BoxedBug(new Bug(kind, nodes));
            Story.Bugs.Of(kind).Add(bug);
            return bug;
        }

        /// <summary>The same, and it sits in a device.</summary>
        public BoxedBug Add(int kind, Nodes nodes, Thing device, Seat seat)
        {
            BoxedBug bug = Add(kind, nodes);
            Rules.Put(device, seat, bug);
            return bug;
        }

        public void PointAt(float x, float y) => pointer.Place = new Vector2(x, y);

        /// <summary>How many of what lies over the controls are seen beyond the rim of the game's screen.</summary>
        public int CountFree()
        {
            var painted = new List<Cutout>();
            bench.PaintOver(painted, this);
            return painted.Count(one => one.IsFree);
        }

        /// <summary>Time passes, and nothing is painted.</summary>
        public void Pass(float seconds) => clock.Advance(seconds, true, true);

        /// <summary>What is painted of one seat, from its first picture to the next seat or the foot.</summary>
        public string[] AtSeat(Seat seat)
        {
            Vector2 place = CornerOf(BenchSpot.On(seat));
            string first = $"fs_bug_host_outline {place.X},{place.Y} (3 3 3)";
            return Over.SkipWhile(line => line != first)
                .TakeWhile((line, at) => at == 0 || !line.EndsWith(" (3 3 3)") || line.StartsWith("fs_bug_frame2_bw"))
                .TakeWhile(line => !line.StartsWith("fs_newbotum")).ToArray();
        }

        public Vector2 CornerOf(BenchSpot place) => Moved + CornerIn(place);

        private static Vector2 CornerIn(BenchSpot place)
        {
            switch (place.Part)
            {
                case BenchPart.Box:
                    return new Vector2(175 + 32 * place.Number, 160 + 32 * Math.Min(place.Kind, 8));
                case BenchPart.Leaf:
                    return new Vector2(37f, 270f);
                case BenchPart.Bin:
                    return new Vector2(5f, 270f);
            }

            Seat seat = place.Seat;
            if (!seat.IsNode)
            {
                return new Vector2(new[] { 512, 544 }[seat.Column] + 16 * seat.Row, 205 + 33 * seat.Row);
            }

            (int x, int y) = new[]
            {
                (528, 108), (551, 162), (503, 162), (478, 108), (503, 61), (551, 61), (577, 108),
            }[seat.Node];
            return new Vector2(x, y);
        }
    }

    /// <summary>A text is its name, and the values behind it.</summary>
    internal sealed class PaintedTexts : IGameTexts
    {
        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) =>
            values.Length == 0 ? name : $"{name}({string.Join(", ", values)})";

        public bool HasText(string name) => true;

        public byte[] Table(string name) => Array.Empty<byte>();
    }

    /// <summary>A board of which only is asked who has the keys.</summary>
    internal sealed class PaintedKeys : IControlBoard
    {
        public BarLook Bars { get; set; }

        public Control PointedAt => throw new NotSupportedException();

        public Control WithKeys { get; set; }

        public void Add(Control control) => throw new NotSupportedException();

        public void Remove(Control control) => throw new NotSupportedException();

        public void Clear() => throw new NotSupportedException();

        public void Write(TextBox box, string text) => throw new NotSupportedException();

        public void Frame(bool isPointers) => throw new NotSupportedException();

        public bool Press(string key, HeldKeys held = HeldKeys.None) => throw new NotSupportedException();

        public bool Offer(string key, HeldKeys held) => throw new NotSupportedException();

        public bool Walk(string key, HeldKeys held) => throw new NotSupportedException();

        public void GoTo(Control control) => throw new NotSupportedException();

        public bool Type(char letter) => throw new NotSupportedException();

        public void Paint(List<Cutout> to) => throw new NotSupportedException();
    }
}
