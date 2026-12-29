using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Play;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The scenes in the whole game: a dialog plays one, and the player has his view again afterwards.</summary>
    public sealed class GameSceneTests
    {
        private static readonly Vector3 FROM = new Vector3(-100f, 0f, 50f);
        private static readonly Vector3 HERE = new Vector3(100f, 200f, 50f);

        private MadeUpFiles files;
        private Parts parts;
        private Game game;
        private Entity clerk;

        [SetUp]
        public void MakeGame()
        {
            files = new MadeUpFiles();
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

        [Test]
        public void WhatASceneLaysOverTheViewIsSeenAndGoesWithTheLevel()
        {
            files.All["scripts/greeting.s"] = new ScriptText()
                .Stands(0, FROM).Stands(1, HERE).Stands(2, new Vector3(400f, 200f, 50f))
                .Orders(1, (0f, "linkent=9:1"), (0.1f, "beam=0,3,0,1,0,0,.5,1,0,0,1000,4,4,0,0,0,0"))
                .Orders(2, (0f, "linkent=9:2")).Orders((0.1f, "flash=FF0000FF,0;flashstyle=1"))
                .Camera((0f, 0)).Lasts(5f).ToBytes();
            Enter();
            Assert.That((game.Shown.Veil, game.Shown.Patches.Count), Is.EqualTo((Vector4.Zero, 0)));

            Pass(0.5f);
            Assert.That(game.Shown.Veil, Is.EqualTo(new Vector4(1f, 0f, 0f, 1f)));
            Assert.That(game.Shown.IsVeilAdded, Is.True);
            Assert.That(game.Shown.Patches, Has.Count.EqualTo(1));

            game.Leave();
            Assert.That((game.Shown.Veil, game.Shown.Patches.Count), Is.EqualTo((Vector4.Zero, 0)));
            Assert.That(game.Shown.IsVeilAdded, Is.False);
        }

        [Test]
        public void ADialogsBlackBarsAreUnderAllThatLiesOverTheLevel()
        {
            files.All["gameflow/room.ape"] = new DialogFile().Switch("1:1", Command.Line("letterbox 60")).Bytes();
            Enter();
            Pass(0.2f);

            Cutout above = game.Shown.Cutouts[0], below = game.Shown.Cutouts[1];
            Assert.That((above.Third.Place.Y, below.First.Place.Y), Is.EqualTo((60f, 420f)));
            Assert.That((above.First.Color, below.First.Color), Is.EqualTo((Vector4.UnitW, Vector4.UnitW)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BlackBarsAreGoneInAnotherStory(bool isOfSave)
        {
            files.All["gameflow/room.ape"] = new DialogFile().Switch("1:1", Command.Line("letterbox 60")).Bytes();
            files.All["maps/yard.bsp"] = new MadeUpMap().ToFile();
            Enter();
            Pass(0.2f);
            Assert.That(game.Shown.BarHeight, Is.EqualTo(60f));

            if (isOfSave)
            {
                game.Continue(new MadeSave("yard", NewLevel));
            }
            else
            {
                game.Begin(new Story());
                game.Enter(() => NewLevel(new EmptyMap("yard")));
            }

            FinishLoading();
            Pass(0.2f);
            Assert.That(game.Shown.BarHeight, Is.EqualTo(0f));
        }

        private static Level NewLevel(IMap map)
        {
            var level = new Level(map) { Weather = new Weather() };
            level.Leader = level.Add(new Dictionary<string, string>());
            level.Space = new Spaces().Enter(level);
            return level;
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
                level.Add(new Dictionary<string, string> { ["classname"] = "clerk", ["sequence"] = "9:2" });
                level.Space = new Spaces().Enter(level);
                return level;
            });
            FinishLoading();
        }

        private void FinishLoading()
        {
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
