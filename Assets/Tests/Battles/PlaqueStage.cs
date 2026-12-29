using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up battle. Oda, Vex and Tam are the party and have their plaques in this order. Each has 100 at most of
    /// health, NRG and bouge, 60 of health and NRG, and no bouge, skill or shield. Gnaw and Nib are the enemies, with
    /// the first two icons; the third place has none any more. Nobody is asked. The plaques are at their places.
    /// </summary>
    internal sealed class PlaqueStage : IGameRecords
    {
        public const int HEALTH = 4;
        public const int NRG = 23;
        public const int BOUGE = 42;

        private const int TOP = 397;
        private const int FRAMES_OF_SLIDE = 40;
        private const float OPAQUE = 0.996f;

        private static readonly Dictionary<string, string> COSTS = new Dictionary<string, string>
        {
            ["Jab"] = "10", ["Mend"] = "30", ["Storm"] = "45", ["Blast"] = "100",
        };

        private readonly Clock clock = new Clock();
        private readonly Party party = new Party();
        private readonly int[] lefts;
        private bool isSettled;

        /// <param name="members">How many are in the party.</param>
        /// <param name="isAtHome">Whether the plaques have come to their places.</param>
        public PlaqueStage(int members = 3, bool isAtHome = true)
        {
            lefts = new[] { new[] { 220 }, new[] { 115, 325 }, new[] { 10, 220, 430 } }[members - 1];
            Choice = new MadeChoice(to => Painter.Note(to, "choice"));
            Screen = new BattleScreen(Choice, Painter, Painter, this, clock, Choices);
            foreach (string name in new[] { "Oda", "Vex", "Tam" }.Take(members))
            {
                Fighter one = Somebody(name, Side.Party);
                party.Members.Add(one.Member);
                Choice.People.Add(one);
                Choice.Bouge.Add(0f);
            }

            Choice.Places.AddRange(new[] { Somebody("Gnaw", Side.Enemy), Somebody("Nib", Side.Enemy), null });
            Begin();
            if (isAtHome)
            {
                Settle();
            }
        }

        public Battle Battle { get; } = new Battle("cellar1", new Level(null), null)
        {
            Phase = Phase.Fighting,
        };

        /// <summary>The player's, from the start menu.</summary>
        public Choices Choices { get; } = new Choices();

        public MadeChoice Choice { get; }

        public PlaquePainter Painter { get; } = new PlaquePainter();

        public BattleScreen Screen { get; }

        public Fighter Oda => Choice.People[0];

        public Fighter Vex => Choice.People[1];

        public Fighter Tam => Choice.People[2];

        public IReadOnlyCollection<GameRecord> All => throw new NotSupportedException();

        public GameRecord Find(string name) => name != null && COSTS.TryGetValue(name, out string cost)
            ? new GameRecord(name, RecordKind.Object, new Dictionary<string, string> { ["bouge_cost"] = cost })
            : null;

        public void Begin()
        {
            isSettled = false;
            Screen.Begin(Battle, null, party);
        }

        /// <summary>Frames without any time, until the plaques are at their places.</summary>
        public void Settle()
        {
            for (int frame = 0; frame < FRAMES_OF_SLIDE; frame++)
            {
                Frame(0f);
            }

            isSettled = true;
        }

        /// <param name="isStill">Whether the game's time stands still, and only the real one goes on.</param>
        public void Frame(float seconds = 0f, bool isStill = false)
        {
            clock.Advance(seconds, isStill, true);
            Screen.Frame(true);
        }

        /// <summary>
        /// Everything but colours alone, from the back to the front. While the plaques are at their places there is a
        /// frame without any time before it, so that what a test has changed is known.
        /// </summary>
        public string[] Paint()
        {
            if (isSettled)
            {
                Frame();
            }

            Painter.Paint(Screen.Paint);
            return Painter.Lines;
        }

        /// <summary>The same when time has gone on and the screen has had no frame.</summary>
        public string[] PaintAlone(float seconds)
        {
            clock.Advance(seconds, false, true);
            Painter.Paint(Screen.Paint);
            return Painter.Lines;
        }

        /// <summary>What <see cref="Paint()"/> gives, with only the lines that have a text in them.</summary>
        public string Paint(string with) => string.Join("; ", Paint().Where(one => one.Contains(with)));

        /// <summary>What a bar shows, in the words of <see cref="PlaqueBar"/>.</summary>
        public string Bar(int top, int of = 0)
        {
            Paint();
            return new PlaqueBar(Painter.Under, lefts[of], TOP + top).Read();
        }

        /// <summary>The colour at a pixel, counted from the corner of the first plaque, under its picture.</summary>
        public string Under(int x, int y) => Look(Painter.Under, lefts[0] + x, TOP + y);

        /// <summary>The mark at a pixel of the screen, with its alpha; "none" without one.</summary>
        public string Mark(int x, int y) => Look(Painter.Over, x, y);

        private static string Look(IEnumerable<Cutout> among, int x, int y)
        {
            Vector4? found = PlaqueCanvas.At(among, x, y);
            return found is Vector4 color
                ? PlaqueCanvas.Hex(color)
                    + (color.W > OPAQUE ? string.Empty : color.W.ToString(" 0.00", CultureInfo.InvariantCulture))
                : "none";
        }

        private Fighter Somebody(string name, Side side)
        {
            var member = new Member(name + " himself")
            {
                Health = 60f, MostHealth = 100f, Nrg = 60f, MostNrg = 100f, MostBouge = 100f,
            };
            var record = new GameRecord(name, RecordKind.Npc, new Dictionary<string, string>());
            var one = new Fighter(member, record, side, Battle.Fighters.Count + 1, null);
            Battle.Fighters.Add(one);
            return one;
        }
    }
}
