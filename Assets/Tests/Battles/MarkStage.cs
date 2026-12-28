using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up fight. Oda and Vex are the party, Gnaw and Nib have the first two icons, and the third place has none.
    /// Everybody has the same box: its middle is 5 to −x, 5 to +y and 10 up from where he stands, and a mark round it
    /// has a radius of 40. There is no spot unless a test makes one, and nobody is asked.
    /// </summary>
    internal sealed class MarkStage
    {
        /// <summary>The radius of a mark, and how far the middle of a side of the ring is from its own.</summary>
        public const float RADIUS = 40f;
        public const float TO_SIDE = 39.5075f;

        /// <summary>The alpha of the marks at the time 0.</summary>
        public const float ALPHA = 0.3f;

        private const float LONGEST = 0.1f;
        private const float EXACT = 0.006f;
        private const int LONG = 40;

        public MarkStage()
        {
            Marks = new BattleMarks(Choice, Painter, Clock);
            Oda = Somebody("Oda", Side.Party, new Vector3(-300f, 0f, 0f));
            Vex = Somebody("Vex", Side.Party, new Vector3(-300f, 200f, 0f));
            Gnaw = Somebody("Gnaw", Side.Enemy, new Vector3(100f, 200f, 10f));
            Nib = Somebody("Nib", Side.Enemy, new Vector3(400f, -200f, 30f));
            Choice.People.AddRange(new[] { Oda, Vex });
            Choice.Places.AddRange(new[] { Gnaw, Nib, null });
            Look(new Vector3(0f, 0f, 1000f));
        }

        public Battle Battle { get; private set; } = NewBattle("cellar1");

        public Clock Clock { get; } = new Clock();

        public MarkChoice Choice { get; } = new MarkChoice();

        public MarkPainter Painter { get; } = new MarkPainter();

        public Shown Shown { get; } = new Shown();

        public BattleMarks Marks { get; }

        public Fighter Oda { get; }

        public Fighter Vex { get; }

        public Fighter Gnaw { get; }

        public Fighter Nib { get; }

        /// <summary>The middle of somebody's box.</summary>
        public static Vector3 Middle(Fighter one) => one.Body.Place + new Vector3(-5f, 5f, 10f);

        /// <summary>A place so far from a middle at an angle, and so much higher.</summary>
        public static Vector3 Off(Vector3 middle, double degrees, float far, float up = 0f)
        {
            double angle = degrees * Math.PI / 180.0;
            return middle + new Vector3((float)Math.Cos(angle) * far, (float)Math.Sin(angle) * far, up);
        }

        public Fighter Somebody(string name, Side side, Vector3 place)
        {
            var record = new GameRecord(name, RecordKind.Npc, new Dictionary<string, string>());
            var one = new Fighter(new Member(name) { Health = 1f }, record, side, Battle.Fighters.Count + 1, null)
            {
                Body = Battle.Level.Add(new Dictionary<string, string>()),
            };
            one.Body.PutAt(place, Vector3.Zero);
            one.Body.Lowest = new Vector3(-25f, -10f, -30f);
            one.Body.Highest = new Vector3(15f, 20f, 50f);
            Battle.Fighters.Add(one);
            return one;
        }

        /// <summary>Makes the next spot, with the numbers of those to which its ways lead.</summary>
        public Spot Lay(Vector3 place, params int[] ways)
        {
            var leading = new List<Way>();
            foreach (int way in ways)
            {
                leading.Add(new Way(way, null));
            }

            Entity entity = Battle.Level.Add(new Dictionary<string, string>());
            entity.PutAt(place, Vector3.Zero);
            var block = new Block(
                BlockKind.Spot, Battle.Spots.Count + 1, place + Vector3.One, Vector3.Zero, Array.Empty<string>(),
                leading, new Dictionary<string, string>());
            var spot = new Spot(block, entity);
            Battle.Spots.Add(spot);
            return spot;
        }

        /// <summary>Another battle begins, with the same spots and nobody in it.</summary>
        public void BeginAnother()
        {
            Battle next = NewBattle("cellar2");
            foreach (Spot spot in Battle.Spots)
            {
                next.Spots.Add(spot);
            }

            Battle = next;
        }

        /// <summary>From where the next frame is seen.</summary>
        public void Look(Vector3 from, Vector3 angles = default, float fieldOfView = 90f) =>
            Shown.Eye = new Eye(from, angles, fieldOfView);

        /// <param name="isStill">Whether the game's time stands still, and only the real one goes on.</param>
        public void Frame(float seconds = 0f, bool isStill = false)
        {
            Clock.Advance(seconds, isStill, true);
            Shown.Patches.Clear();
            Marks.Show(Battle, Shown);
        }

        /// <summary>Frames without any time, after which nothing glides or rises any more.</summary>
        public void Settle()
        {
            for (int frame = 0; frame < LONG; frame++)
            {
                Frame();
            }
        }

        /// <summary>Lets the time go on without a frame.</summary>
        public void Wait(double seconds)
        {
            for (double left = seconds; left > 0.0; left -= LONGEST)
            {
                Clock.Advance((float)Math.Min(left, LONGEST), false, true);
            }
        }

        /// <summary>What a frame shows through a place, from an eye that is so far off it.</summary>
        public MarkSight See(Vector3 place, Vector3 off)
        {
            Look(place + off);
            Frame();
            return MarkSight.Along(Shown.Patches, place + off, place);
        }

        /// <summary>
        /// The same from outside of something round and from above, so that the line meets only its nearer side.
        /// </summary>
        public MarkSight SeeOutside(Vector3 middle, double degrees, float far, float up) =>
            See(Off(middle, degrees, far, up), Off(Vector3.Zero, degrees, 40f, 60f));

        /// <summary>The same from its inside, so that the line meets only the farther side.</summary>
        public MarkSight SeeInside(Vector3 middle, double degrees, float far, float up) =>
            See(Off(middle, degrees, far, up), Off(Vector3.Zero, degrees, -40f, 60f));

        /// <summary>The texts that rise, as <see cref="MarkPainter.Read"/> says them.</summary>
        public string Numbers() => string.Join("; ", Painter.Read(Marks.Paint));

        /// <summary>Holds a sight against a colour and an alpha.</summary>
        public static void Hold(MarkSight seen, Vector3 color, float alpha)
        {
            string wanted = $"{color * alpha}, covers {alpha}, but there is {seen}";
            Assert.That((seen.Color - color * alpha).Length(), Is.LessThan(EXACT), wanted);
            Assert.That(seen.Cover, Is.EqualTo(alpha).Within(EXACT), wanted);
        }

        public static void HoldNothing(MarkSight seen) => Hold(seen, Vector3.Zero, 0f);

        private static Battle NewBattle(string name) =>
            new Battle(name, new Level(null), null) { Phase = Phase.Fighting };
    }
}
