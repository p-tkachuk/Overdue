using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;
using Overdue.Talks;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A level of a few solids with the leader, who stands in its middle, faces along X and is held, as while a window
    /// is open, and with "anna", 400 units before him, whom the player has chosen. The walking view is behind him. Each
    /// frame is a fiftieth of a second, so that a tick comes with every fifth.
    /// </summary>
    internal sealed class TalkViewStage
    {
        /// <summary>Frames after which the view stands where it is to be, unless it is told to go slowly.</summary>
        public const int LONG = 400;

        private const float FRAME = 0.02f;

        private readonly TalkViewFile files = new TalkViewFile();
        private readonly MapOfBodies map;
        private ITalkViewRun run;

        public TalkViewStage(params Solid[] solids)
        {
            map = new MapOfBodies(solids);
            View = TalkViewUnderTest.Create(files, Clock, Holds, Views, Pointer, Lens, Dialogs, Console);
            Level = MakeLevel();
            Anna = Add("anna", new Vector3(400f, 0f, 0f));
            Choice.PointedAt = Anna;
            Holds.Take(Holder.Talk, Things.Leader);
            Views[Holder.Walking] = new Eye(new Vector3(-64f, 0f, 90f), new Vector3(15f, 0f, 0f), 90f);
            Enter();
        }

        public ITalkView View { get; }

        public Clock Clock { get; } = new Clock();

        public Holds Holds { get; } = new Holds();

        public Views Views { get; } = new Views();

        /// <summary>It lies in the middle of the picture at first.</summary>
        public Pointer Pointer { get; } = new Pointer { Place = new Vector2(320f, 240f) };

        public TalkViewLens Lens { get; } = new TalkViewLens();

        public TalkViewTable Dialogs { get; } = new TalkViewTable();

        public TalkViewTable Console { get; } = new TalkViewTable();

        public TalkViewWalking Walking { get; } = new TalkViewWalking();

        public TalkViewChoice Choice { get; } = new TalkViewChoice();

        /// <summary>The numbers that a line can name.</summary>
        public Dictionary<string, double> Numbers { get; } = new Dictionary<string, double>();

        public Level Level { get; private set; }

        public Entity Hero => Level.Leader;

        public Entity Anna { get; }

        /// <summary>What the file has that describes views.</summary>
        public string Kinds
        {
            set => files.Kinds = value;
        }

        /// <summary>Whether the time stands still.</summary>
        public bool IsStill { get; set; }

        public bool HasTheView => Holds.Of(Things.View) == Holder.Talk;

        /// <summary>Where the talk is seen from.</summary>
        public Eye Eye => Views[Holder.Talk];

        /// <summary>Whether he can be walked, as after a window.</summary>
        public bool IsHeroFree
        {
            set
            {
                if (value)
                {
                    Holds.LetGo(Holder.Talk, Things.Leader);
                }
                else
                {
                    Holds.Take(Holder.Talk, Things.Leader);
                }
            }
        }

        public void Enter() => run = View.Enter(Level, Walking, Choice);

        /// <param name="words">Further words, each key before its value.</param>
        public Entity Add(string name, Vector3 place, params string[] words)
        {
            Entity entity = AddTo(Level, place, name);
            for (int index = 0; index < words.Length; index += 2)
            {
                entity.SetWord(words[index], words[index + 1]);
            }

            return entity;
        }

        /// <summary>Something that is made of a solid, such as a door. The level is entered anew with it.</summary>
        public Entity AddBody(string name, Vector3 place, Solid solid)
        {
            Entity entity = AddTo(Level, place, name);
            entity.Look.Body = map.Add(solid);
            entity.Lowest = map.Bodies[entity.Look.Body].Lowest;
            entity.Highest = map.Bodies[entity.Look.Body].Highest;
            entity.Stops = Stops.Body;
            Level.Space = new Spaces().Enter(Level);
            Enter();
            return entity;
        }

        /// <summary>A window opens in which one talks to the other.</summary>
        public void Open(string speaker, string listener, WindowView view = null) =>
            View.Look(new WindowTalk { Speaker = speaker, Listener = listener }, view ?? new WindowView());

        /// <summary>One opens in which nobody talks.</summary>
        public void Open(WindowView view) => View.Look(null, view);

        /// <summary>Runs lines of a dialog, one behind the other.</summary>
        public TalkViewStage Say(params string[] lines) => Say(Dialogs, lines);

        public TalkViewStage SayToConsole(params string[] lines) => Say(Console, lines);

        public TalkViewStage Go(int frames = 1)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                Clock.Advance(FRAME, IsStill, isBattleStill: false);
                Level.Ticks += Clock.IsTick ? 1 : 0;
                run.Frame();
            }

            return this;
        }

        /// <summary>The frames up to the one with the next tick, and that one.</summary>
        public void GoToTick()
        {
            for (long now = Level.Ticks; Level.Ticks == now;)
            {
                Go();
            }
        }

        /// <summary>So many units from a place, in a direction of a yaw and a pitch that is above 0 for down.</summary>
        public static Vector3 From(Vector3 place, float yaw, float pitch, float distance)
        {
            (float left, float down) = (yaw * MathF.PI / 180f, pitch * MathF.PI / 180f);
            return place + distance * new Vector3(
                MathF.Cos(down) * MathF.Cos(left), MathF.Cos(down) * MathF.Sin(left), -MathF.Sin(down));
        }

        public void AssertPlace(Vector3 expected, float within = 0.3f) => Assert.That(
            Vector3.Distance(Eye.Place, expected), Is.LessThan(within), $"It is at {Eye.Place}, not {expected}.");

        /// <summary>That it stands somewhere, wherever that is, and looks at a place.</summary>
        public void AssertLooksAt(Vector3 place, float within = 0.3f)
        {
            float distance = Vector3.Distance(Eye.Place, place);
            Vector3 end = From(Eye.Place, Eye.Angles.Y, Eye.Angles.X, distance);
            Assert.That(Vector3.Distance(end, place), Is.LessThan(within), $"It looks at {end}, not {place}.");
        }

        private TalkViewStage Say(TalkViewTable table, string[] lines)
        {
            foreach (string line in lines)
            {
                Assert.That(table.Run(new TalkViewCall(line, Numbers)), Is.True, $"Nobody carries out \"{line}\".");
            }

            return this;
        }

        private Level MakeLevel()
        {
            var level = new Level(map) { Ticks = 100 };
            level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["targetname"] = "world" });
            level.Leader = AddTo(level, Vector3.Zero, "hero");
            level.Leader.SetWord("classname", "character_hero");
            level.Space = new Spaces().Enter(level);
            return level;
        }

        private static Entity AddTo(Level level, Vector3 place, string name)
        {
            Entity entity = level.Add(new Dictionary<string, string> { ["targetname"] = name });
            entity.PutAt(place, Vector3.Zero);
            entity.Lowest = new Vector3(-12f, -12f, 0f);
            entity.Highest = new Vector3(12f, 12f, 64f);
            entity.Stops = Stops.Box;
            return entity;
        }
    }
}
