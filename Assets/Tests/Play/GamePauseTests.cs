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
    /// <summary>A pause in the whole game: what stands still, and what does not.</summary>
    public sealed class GamePauseTests
    {
        private const float FRAME = 0.0625f;
        private const string PAUSE = "F10";

        // How wide and high the picture of a font is.
        private const int SHEET = 256;

        // In the window of the dialog, where a click closes it.
        private static readonly Vector2 WINDOW = new Vector2(320f, 80f);

        private Parts parts;
        private Game game;

        private bool IsWindowOpen => game.Story.Open.Find(10005) >= 0;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile()
                .Window("1:5").Switch("1:1", Command.Goto("1:5")).Bytes();
            files.All["graphics/fonts/prochars.pcx"] =
                MadeUpPictures.Pcx(SHEET, SHEET, new byte[SHEET * SHEET], new byte[768]);
            files.All["graphics/menu/pause.tga"] = MadeUpPictures.Tga(2, 1, 1, 24, 0, 0, 255);
            parts = MadeUpParts.Of(files, _ => { });
            game = new Game(parts, null);
            parts.Keys.Bind("p", "pause");
            game.Begin(new Story());
            Enter();
            Run(4);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [TestCase(PAUSE)]
        [TestCase("p")]
        public void TheLevelStandsStillUntilItIsOver(string key)
        {
            int cutouts = game.Shown.Cutouts.Count;
            Tap(key);
            long ticks = game.Level.Ticks;
            long played = game.Story.Played;
            Run(8);
            Assert.That((game.Level.Ticks, game.Story.Played, game.IsStill), Is.EqualTo((ticks, played, true)));
            Assert.That(game.Shown.Cutouts, Has.Count.EqualTo(cutouts + 1), "The window stays, and a picture says why.");

            Tap(key);
            Run(8);

            Assert.That(game.Level.Ticks, Is.EqualTo(ticks + 5).Within(1));
            Assert.That(game.Story.Played, Is.EqualTo(played + 500).Within(100));
            Assert.That(game.Shown.Cutouts, Has.Count.EqualTo(cutouts));
        }

        [Test]
        public void AClickThatEndsItDoesNothingElse()
        {
            Tap(PAUSE);
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange("MOUSE1", true) }, WINDOW, mouseButtons: 1));
            Assert.That(game.IsStill, Is.False);
            for (int frame = 0; frame < 3; frame++)
            {
                game.Frame(new FrameInput(FRAME, null, WINDOW, mouseButtons: 1));
            }

            game.Frame(new FrameInput(FRAME, new[] { new KeyChange("MOUSE1", false) }, WINDOW));
            Run(2);
            Assert.That(IsWindowOpen);

            game.Frame(new FrameInput(FRAME, new[] { new KeyChange("MOUSE1", true) }, WINDOW, mouseButtons: 1));
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange("MOUSE1", false) }, WINDOW));
            Run(2);
            Assert.That(IsWindowOpen, Is.False);
        }

        [Test]
        public void NothingIsClickedInOne()
        {
            Tap("p");
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange("MOUSE1", true) }, WINDOW, mouseButtons: 1));
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange("MOUSE1", false) }, WINDOW));
            Tap("p");
            Run(2);
            Assert.That(IsWindowOpen);
        }

        [Test]
        public void TheProgramEndsWhenThePlayerWantsTo()
        {
            Tap(PAUSE);
            Assert.That(game.IsOver, Is.False);
            Tap("ENTER");
            Assert.That(game.IsOver);
        }

        [Test]
        public void AMenuGoesOnInOneAndItIsStillThereAfterwards()
        {
            game.Leave();
            game.Begin(new Story());
            Enter(sequence: "0:0");
            Tap("p");
            parts.Console.Add("mainmenu");
            Run(32);
            Assert.That((game.Holds.Of(Things.Keys), game.IsStill), Is.EqualTo((Holder.Menu, false)));

            Tap("ESCAPE");
            Run(32);

            Assert.That((game.Holds.Of(Things.Keys), game.IsStill), Is.EqualTo((Holder.Walking, true)));
        }

        [Test]
        public void AnotherLevelEndsIt()
        {
            Tap("p");
            Enter();
            Assert.That(game.IsStill, Is.False);
        }

        [Test]
        public void AToolThatHasTheKeysIsAskedFirst()
        {
            game.Holds.Take(Holder.Tool, Things.Keys);
            Tap(PAUSE);
            Assert.That(game.IsStill, Is.False);
        }

        private void Tap(string key)
        {
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange(key, true) }));
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange(key, false) }));
        }

        private void Run(int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                game.Frame(new FrameInput(FRAME));
            }
        }

        private void Enter(string sequence = "1:1")
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("room"));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = sequence });
                level.Leader = level.Add(new Dictionary<string, string>());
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
