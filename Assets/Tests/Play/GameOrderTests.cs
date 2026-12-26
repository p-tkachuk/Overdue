using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// The orders of the dialogs in the whole game: somebody does what he is told, and the dialog goes on.
    /// </summary>
    public sealed class GameOrderTests
    {
        private const float FRAME = 0.05f;
        private static readonly Vector3 GATE = new Vector3(300f, 100f, 0f);

        private Parts parts;
        private Game game;
        private Entity clerk;

        private Variables Variables => game.Story.Variables;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile()
                .Switch(
                    "1:1", Command.Line("AI_GrabEntity PlayerChar0 hero"), Command.Line("AI_GrabEntity clerk clerk"),
                    Command.Line("AI_SetCompletionCallback clerk 1:2"), Command.Line("AI_SeekAndFace clerk gate"))
                .Switch(
                    "1:2", Command.Set("arrived", 1), Command.Line("AI_ReleaseEntity hero"),
                    Command.Line("AI_ReleaseEntity clerk"))
                .Bytes();
            parts = MadeUpParts.Of(files, _ => { });
            game = new Game(parts, null);
            game.Begin(new Story());
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void SomebodyGoesWhereADialogSendsHimAndItGoesOnWhenHeIsThere()
        {
            Enter();
            Pass(0.5f);
            Assert.That(clerk.Driver, Is.EqualTo(Driver.Walk));
            Assert.That(clerk.Place.X, Is.GreaterThan(10f).And.LessThan(290f));
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
            Assert.That(Variables.Number("arrived"), Is.Zero);

            Pass(10f);
            Assert.That(Variables.Number("arrived"), Is.EqualTo(1));
            Assert.That(new Vector2(clerk.Place.X, clerk.Place.Y), Is.EqualTo(new Vector2(GATE.X, GATE.Y)));
            Assert.That(clerk.Angles.Y, Is.EqualTo(90f));
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
        }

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
                var level = new Level(new EmptyMap("room", MadeUpSolids.Floor(0f)));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
                level.Leader = level.Add(new Dictionary<string, string>());
                var lowest = new Vector3(-16f, -16f, 0f);
                var highest = new Vector3(16f, 16f, 64f);
                clerk = level.Add(
                    new Dictionary<string, string> { ["classname"] = "clerk", ["targetname"] = "clerk" },
                    new EntityKind("clerk", Nature.Character, lowest: lowest, highest: highest, isSolid: true, speed: 8f));
                clerk.PutAt(new Vector3(0f, 0f, 1f / 32f), Vector3.Zero);
                clerk.Lowest = lowest;
                clerk.Highest = highest;
                clerk.Stops = Stops.Box;
                level.Add(new Dictionary<string, string> { ["classname"] = "path_corner", ["targetname"] = "gate" })
                    .PutAt(GATE, new Vector3(0f, 90f, 0f));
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
    }
}
