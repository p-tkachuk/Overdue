using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A shooting game of the dialogs in the whole game: a shot flies until it meets somebody, and the entry that waits
    /// for the two runs. So does the one for the leader and whom he walks into.
    /// </summary>
    public sealed class GameAimTests
    {
        private const float FRAME = 0.05f;
        private const string KEY = "w";

        private Parts parts;
        private Game game;
        private Entity shot, target, guard;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All["gameflow/range.ape"] = new DialogFile()
                .Switch(
                    "1:1", Command.Line("SetCollisionCallback shot target 1:2"),
                    Command.Line("SetCollisionCallback guard hero 1:3"),
                    Command.Line("AI_FindEntity @one shot"),
                    Command.Line("AI_SetVelocityXYZ @one 400 0 0"))
                .Switch("1:2", Command.Set("hits", new Sum("hits", "+", 1)), Command.Set("whom", "collideB"))
                .Switch("1:3", Command.Set("touches", new Sum("touches", "+", 1)))
                .Bytes();
            parts = MadeUpParts.Of(files, _ => { });
            parts.Keys.Bind(KEY, "+forward");
            game = new Game(parts, null);
            game.Begin(new Story());
            Enter();
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void AShotFliesUntilItMeetsItsTarget()
        {
            Assert.That(shot.Driver, Is.EqualTo(Driver.Flight));
            Pass(0.3f);
            Assert.That(shot.Place.X, Is.InRange(80f, 160f));
            Assert.That(Number("hits"), Is.Zero);

            Pass(1f);
            Assert.That(shot.Place.X, Is.InRange(250f, 280f));
            Assert.That(shot.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(Number("hits"), Is.EqualTo(1));
            Assert.That(Number("whom"), Is.EqualTo(target.Number));
        }

        [Test]
        public void WhomTheLeaderWalksIntoHasAnEntryToo()
        {
            Pass(1f);
            Assert.That(Number("touches"), Is.Zero);

            game.Frame(new FrameInput(FRAME, new[] { new KeyChange(KEY, true) }));
            Pass(1.5f);

            Assert.That(game.Level.Leader.Place.X, Is.LessThan(guard.Place.X));
            Assert.That(Number("touches"), Is.Positive);
        }

        private double Number(string name) => game.Story.Variables.Number(name);

        private void Pass(float seconds)
        {
            for (float passed = 0f; passed < seconds - FRAME / 2f; passed += FRAME)
            {
                game.Frame(new FrameInput(FRAME));
            }
        }

        private void Enter()
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("range", MadeUpSolids.Floor(0f)));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
                level.Leader = Add(level, "hero", Nature.Member, Vector3.Zero, 72f);
                guard = Add(level, "guard", Nature.Character, new Vector3(100f, 0f, 0f), 72f);
                shot = Add(level, "shot", Nature.Flyer, new Vector3(0f, 200f, 30f), 32f);
                target = Add(level, "target", Nature.Thing, new Vector3(300f, 200f, 0f), 72f);
                level.Space = new Spaces().Enter(level);
                return level;
            });
            Stopwatch waited = Stopwatch.StartNew();
            while (game.IsLoading)
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                game.Frame(new FrameInput(0f));
                Thread.Sleep(1);
            }
        }

        private static Entity Add(Level level, string name, Nature nature, Vector3 place, float height)
        {
            var lowest = new Vector3(-16f, -16f, 0f);
            var highest = new Vector3(16f, 16f, height);
            Entity one = level.Add(
                new Dictionary<string, string> { ["classname"] = name, ["targetname"] = name },
                new EntityKind(name, nature, lowest: lowest, highest: highest, isSolid: true, speed: 8f));
            one.PutAt(place + new Vector3(0f, 0f, 1f / 32f), Vector3.Zero);
            one.Lowest = lowest;
            one.Highest = highest;
            one.Stops = Stops.Box;
            return one;
        }
    }
}
