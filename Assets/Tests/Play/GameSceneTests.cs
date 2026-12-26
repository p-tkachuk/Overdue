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
    /// <summary>The scenes in the whole game: a dialog plays one, and the player has his view again afterwards.</summary>
    public sealed class GameSceneTests
    {
        private static readonly Vector3 FROM = new Vector3(-100f, 0f, 50f);
        private static readonly Vector3 HERE = new Vector3(100f, 200f, 50f);

        private Parts parts;
        private Game game;
        private Entity clerk;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile()
                .Switch("1:1", Command.Scene("greeting 0 1:2")).Switch("1:2", Command.Set("done", 1)).Bytes();
            files.All["scripts/greeting.s"] = new ScriptText()
                .Stands(0, FROM).Stands(1, HERE).Orders(1, (0f, "linkent=9:1")).Camera((0f, 0)).Lasts(0.5f).ToBytes();
            parts = MadeUpParts.Of(files, _ => { });
            game = new Game(parts, null);
            game.Begin(new Story());
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ASceneOfADialogHasTheViewUntilItEnds()
        {
            Enter();
            Pass(0.3f);
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Scene));
            Assert.That(game.Holds.Of(Things.View), Is.EqualTo(Holder.Scene));
            Assert.That(Vector3.Distance(game.Shown.Eye.Place, FROM), Is.LessThan(0.1f));
            Assert.That(Vector3.Distance(clerk.Place, HERE), Is.LessThan(0.1f));
            Assert.That(clerk.Driver, Is.EqualTo(Driver.Scene));
            Assert.That(game.Story.Variables.Number("done"), Is.Zero);

            // The rest of it, and the way back to his view.
            Pass(1.6f);
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(game.Holds.Of(Things.View), Is.EqualTo(Holder.Walking));
            Assert.That(clerk.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(game.Story.Variables.Number("done"), Is.EqualTo(1));
        }

        [Test]
        public void ALevelThatIsLeftTakesItsSceneAlong()
        {
            Enter();
            Pass(0.3f);
            game.Leave();

            Assert.That(game.Holds.Of(Things.View), Is.EqualTo(Holder.Walking));
            Assert.That(game.Story.Variables.Number("done"), Is.Zero);
        }

        private void Pass(float seconds)
        {
            const float FRAME = 0.05f;
            for (float passed = 0f; passed < seconds - FRAME / 2f; passed += FRAME)
            {
                game.Frame(new FrameInput(FRAME));
            }
        }

        private void Enter()
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("room"));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
                level.Leader = level.Add(new Dictionary<string, string>());
                clerk = level.Add(new Dictionary<string, string> { ["classname"] = "clerk", ["sequence"] = "9:1" });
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
