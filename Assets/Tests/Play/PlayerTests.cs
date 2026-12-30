using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Play;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// The player's keys and mouse, from the frame they come in with to the leader, the view of him and what he uses.
    /// </summary>
    public sealed class PlayerTests
    {
        private const string KEY = "w";
        private const float FRAME = 1f / 64f;

        private readonly List<string> logged = new List<string>();

        private Parts parts;
        private Game game;

        private Entity Leader => game.Level.Leader;

        [SetUp]
        public void MakeGame()
        {
            logged.Clear();
            var files = new MadeUpFiles();
            files.All["maps/nowhere.bsp"] = new byte[0];
            parts = MadeUpParts.Of(files, logged.Add);
            game = new Game(parts, null);
            parts.Keys.Bind(KEY, "+forward");
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void HeWalksWhileTheKeyIsHeldAndTheViewComesAfterHim()
        {
            Enter();
            Run(0.2f);
            Assert.That(Leader.Place.X, Is.Zero);
            Assert.That(game.IsPointerAway, Is.False);
            float behind = game.Shown.Eye.Place.X;
            Assert.That(behind, Is.LessThan(0f));
            Assert.That(game.Shown.Pointer, Is.SameAs(game.FloatingPointer));

            Run(1f, new KeyChange(KEY, true));
            float gone = Leader.Place.X;
            Assert.That(gone, Is.GreaterThan(50f));
            Assert.That(game.IsPointerAway, "The mouse turns him.");
            Assert.That(game.Shown.Eye.Place.X, Is.GreaterThan(behind + 25f));

            Run(1f, new KeyChange(KEY, false));
            float stopped = Leader.Place.X;
            Run(1f);
            Assert.That(Leader.Place.X, Is.EqualTo(stopped).Within(0.1f));
            Assert.That(game.IsPointerAway, Is.False);
        }

        [Test]
        public void ThePointerIsInTheMiddleAgainWhenHeStops()
        {
            var middle = new Vector2(320f, 240f);
            Enter();
            Run(0.2f);
            game.Frame(new FrameInput(FRAME, pointerPlace: new Vector2(500f, 100f)));
            Assert.That(game.TakePointerMove(), Is.Null);

            Run(FRAME, new KeyChange(KEY, true));
            Assert.That(game.FloatingPointer.IsShown, Is.False);
            Assert.That(game.TakePointerMove(), Is.EqualTo(middle));

            // From here on App says that it is there.
            for (int frame = 0; frame < 20; frame++)
            {
                game.Frame(new FrameInput(FRAME, pointerPlace: middle));
                Assert.That(game.TakePointerMove(), Is.Null, "It is brought there once.");
            }

            game.Frame(new FrameInput(FRAME, new[] { new KeyChange(KEY, false) }, middle));
            Assert.That(game.FloatingPointer.IsShown);
            Assert.That(game.TakePointerMove(), Is.Null);

            Run(FRAME, new KeyChange(KEY, true));
            Assert.That(game.TakePointerMove(), Is.EqualTo(middle), "He walks again.");
        }

        [Test]
        public void TheMouseTurnsTheViewWhileHeWalks()
        {
            foreach (string name in new[] { "sensitivity", "m_yaw", "m_pitch" })
            {
                parts.Settings.Set(name, 1f);
            }

            Enter();
            Run(0.2f, new KeyChange(KEY, true));
            float yaw = game.Shown.Eye.Angles.Y;
            game.Frame(new FrameInput(FRAME, mouseStep: new Vector2(20f, 0f)));
            Run(0.5f);
            Assert.That(game.Shown.Eye.Angles.Y, Is.EqualTo(yaw - 20f).Within(0.5f));
        }

        [Test]
        public void AClickChoosesWhoIsUnderThePointer()
        {
            Enter();
            Entity other = game.Level.Add(new Dictionary<string, string> { ["sequence"] = "12:34" });
            other.Lowest = new Vector3(-16f, -16f, 0f);
            other.Highest = new Vector3(16f, 16f, 72f);
            other.PutAt(new Vector3(100f, 60f, 0.05f), Vector3.Zero);
            other.Stops = Stops.Box;
            Run(0.2f);
            Assert.That(game.FloatingPointer.IsShown);
            Click(other.Place + new Vector3(0f, 0f, 50f));
            Assert.That(logged.FindAll(line => line.Contains("12:34")), Has.Count.EqualTo(1));

            Run(1f, new KeyChange("w", true));
            Assert.That(game.FloatingPointer.IsShown, Is.False, "The mouse turns him.");
        }

        [Test]
        public void ADoorOpensWithAClickAndShutsAgain()
        {
            Entity door = null;
            Enter((level, map) =>
            {
                door = level.Add(new Dictionary<string, string>
                {
                    ["classname"] = "func_door", ["sequence"] = "9999:9999", ["angle"] = "-1", ["wait"] = "1",
                });
                door.Look.Body = map.Add(MadeUpSolids.Block(new Vector3(80f, 20f, 0f), new Vector3(90f, 100f, 72f)));
                door.Lowest = map.Bodies[door.Look.Body].Lowest;
                door.Highest = map.Bodies[door.Look.Body].Highest;
                door.Stops = Stops.Body;
            });
            Run(0.5f);
            Assert.That(door.Place, Is.EqualTo(Vector3.Zero));

            Click(new Vector3(80f, 60f, 50f));
            Run(1f);
            Assert.That(door.Place.Z, Is.EqualTo(64f), "All its height but for the usual 8.");
            Run(2f);
            Assert.That(door.Place, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void AnExitLeadsToTheNextMapAtTheEndOfTheFrame()
        {
            Entity exit = null;
            Enter((level, map) => exit = AddZone(
                level, new Vector3(100f, 0f, 0f), "trigger_changelevel", "map", "nowhere", "target", "gate"));
            Entity leader = game.Level.Leader;
            Run(0.5f);
            Assert.That(game.IsLoading, Is.False);

            leader.PutAt(exit.Place + new Vector3(100f, 0f, leader.Place.Z), leader.Angles);
            Run(FRAME);

            Assert.That(game.IsLoading);
            Assert.That(game.Level, Is.Null);
        }

        [Test]
        public void AStreamThrowsHim()
        {
            Enter((level, map) => AddZone(
                level, Vector3.Zero, "trigger_push", "angle", "0", "speed", "30"));
            float before = game.Level.Leader.Place.X;

            Run(0.5f);

            Assert.That(game.Level.Leader.Place.X, Is.GreaterThan(before + 50f));
        }

        [Test]
        public void PeopleGoTheirWaysAndGiveWayToHim()
        {
            Entity walker = null;
            Entity idler = null;
            Enter((level, map) =>
            {
                AddCorner(level, new Vector3(0f, 200f, 0f), "one", "two");
                AddCorner(level, new Vector3(400f, 200f, 0f), "two", "one");
                walker = AddSomebody(level, new Vector3(0f, 200f, 0.05f), "one");
                idler = AddSomebody(level, new Vector3(60f, 0f, 0.05f), "home");
            });
            Vector3 before = walker.Place;
            Run(1f);
            Assert.That(Vector3.Distance(walker.Place, before), Is.InRange(50f, 90f), "80 units in a second.");
            Assert.That(idler.Place.X, Is.EqualTo(60f));

            Run(1f, new KeyChange(KEY, true));
            Assert.That(idler.Place.X, Is.GreaterThan(80f));
        }

        private static void AddCorner(Level level, Vector3 place, string name, string next) =>
            level.Add(new Dictionary<string, string>
            {
                ["classname"] = "path_corner", ["targetname"] = name, ["target"] = next,
            }).PutAt(place, Vector3.Zero);

        private static Entity AddSomebody(Level level, Vector3 place, string target)
        {
            Entity one = level.Add(
                new Dictionary<string, string> { ["target"] = target },
                new EntityKind("character_clerk", Nature.Character, speed: 8f));
            one.Lowest = new Vector3(-16f, -16f, 0f);
            one.Highest = new Vector3(16f, 16f, 64f);
            one.PutAt(place, Vector3.Zero);
            one.Stops = Stops.Box;
            return one;
        }

        // A zone that nobody sees, 60 units to every side of a place on the ground.
        private static Entity AddZone(Level level, Vector3 place, string name, params string[] words)
        {
            var all = new Dictionary<string, string> { ["classname"] = name };
            for (int index = 0; index < words.Length; index += 2)
            {
                all[words[index]] = words[index + 1];
            }

            Entity zone = level.Add(all);
            zone.Lowest = place - new Vector3(60f, 60f, 0f);
            zone.Highest = place + new Vector3(60f, 60f, 100f);
            zone.Stops = Stops.Zone;
            zone.Look.IsHidden = true;
            return zone;
        }

        // Clicks on a place in the level, wherever the eye has it on the picture.
        private void Click(Vector3 at)
        {
            const string CLICK = "MOUSE1";
            parts.Keys.Bind(CLICK, "+lmb");
            Vector2 place = SeenPlace.Of(game.Shown.Eye, at);
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange(CLICK, true) }, place));
        }

        [TestCase(Holder.Menu)]
        [TestCase(Holder.Tool)]
        public void WhoHasTheKeysKeepsThemFromTheGame(Holder holder)
        {
            Enter();
            Run(0.5f, new KeyChange(KEY, true));
            game.Holds.Take(holder, Things.Keys);
            Run(0.5f, new KeyChange(KEY, false));
            float stopped = Leader.Place.X;
            Run(0.5f, new KeyChange(KEY, true));
            Assert.That(Leader.Place.X, Is.EqualTo(stopped).Within(0.1f));
        }

        [Test]
        public void AKeyThatGoesUpWhileALevelIsLoadingIsLetGo()
        {
            Enter();
            Run(0.5f, new KeyChange(KEY, true));
            Enter(new KeyChange(KEY, false));
            Run(0.5f);
            Assert.That(Leader.Place.X, Is.Zero);
        }

        [Test]
        public void ThePictureIsOfTheOneWhoHasTheView()
        {
            Enter();
            var eye = new Eye(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 0f), 60f);
            game.Views[Holder.Tool] = eye;
            game.Holds.Take(Holder.Tool, Things.View);
            Run(0.1f);
            Assert.That(game.Shown.Eye, Is.EqualTo(eye));
            Assert.That(game.Shown.Near, Is.Empty);
            game.Holds.LetGo(Holder.Tool, Things.View);
            Run(0.1f);
            Assert.That(game.Shown.Eye, Is.Not.EqualTo(eye));
        }

        // Our map inspector flies through a level with nobody in it, and lets somebody in to walk from where it is.
        [Test]
        public void TheLevelRunsOnWithoutItsLeaderAndAnotherWhoComesInIsWalked()
        {
            const Things IN_FLIGHT = Things.Keys | Things.Pointer | Things.Leader | Things.View;
            Enter();
            Run(0.3f, new KeyChange(KEY, true));
            Run(0.2f, new KeyChange(KEY, false));
            Level level = game.Level;
            var eye = new Eye(new Vector3(0f, 200f, 24f), Vector3.Zero, 90f);

            level.Remove(Leader);
            game.Views[Holder.Tool] = eye;
            game.Holds.Take(Holder.Tool, IN_FLIGHT);
            Run(1f, new KeyChange(KEY, true));
            Run(0.2f, new KeyChange(KEY, false));
            Assert.That(Leader, Is.Null);
            Assert.That(game.Shown.Eye, Is.EqualTo(eye));

            Entity next = level.Add(new Dictionary<string, string>());
            next.Lowest = new Vector3(-12f, -12f, 0f);
            next.Highest = new Vector3(12f, 12f, 64f);
            next.PutAt(new Vector3(0f, 200f, 0.05f), Vector3.Zero);
            level.Leader = next;
            next.Stops = Stops.Box;
            next.Look.IsHidden = true;
            game.Holds.LetGo(Holder.Tool, IN_FLIGHT);
            Run(0.2f);
            Run(1f, new KeyChange(KEY, true));

            Assert.That(next.Place.X, Is.GreaterThan(50f));
            Assert.That(next.Place.Y, Is.EqualTo(200f).Within(0.1f));
            Assert.That(game.Shown.Eye, Is.Not.EqualTo(eye), "The view comes after him.");
        }

        // He stands on a floor that goes on for a long way.
        private void Enter(params KeyChange[] meanwhile) => Enter(null, meanwhile);

        /// <param name="add">Puts more into it, with bodies of the map; null for nothing.</param>
        private void Enter(Action<Level, MapOfBodies> add, params KeyChange[] meanwhile)
        {
            var isTold = new TaskCompletionSource<bool>();
            game.Enter(() =>
            {
                isTold.Task.Wait();
                var map = new MapOfBodies(new Solid[] { MadeUpSolids.Floor(0f) });
                var level = new Level(map);
                level.Leader = level.Add(new Dictionary<string, string>());
                level.Leader.Lowest = new Vector3(-12f, -12f, 0f);
                level.Leader.Highest = new Vector3(12f, 12f, 64f);
                level.Leader.PutAt(new Vector3(0f, 0f, 0.05f), Vector3.Zero);
                level.Leader.Stops = Stops.Box;
                add?.Invoke(level, map);
                level.Space = new Spaces().Enter(level);
                return level;
            });
            game.Frame(new FrameInput(0f, meanwhile));
            isTold.SetResult(true);
            Stopwatch waited = Stopwatch.StartNew();
            while (game.IsLoading && waited.Elapsed.TotalSeconds < 10)
            {
                game.Frame(new FrameInput(0f));
                Thread.Sleep(1);
            }

            Assert.That(game.Level, Is.Not.Null);
        }

        // The keys go down and up in the first frame.
        private void Run(float seconds, params KeyChange[] keys)
        {
            for (float passed = 0f; passed < seconds; passed += FRAME)
            {
                game.Frame(new FrameInput(FRAME, passed == 0f ? keys : null));
            }
        }
    }
}
