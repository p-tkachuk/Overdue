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
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The dialogs in the whole game: when what of them runs.</summary>
    public sealed class GameDialogTests
    {
        private const string ROOM =
            "{ \"classname\" \"worldspawn\" \"sequence\" \"1:1\" }{ \"classname\" \"path_corner\" \"origin\" \"8 16 24\" }";

        // How wide and high the picture of a font is.
        private const int SHEET = 256;

        private MadeUpFiles files;
        private Parts parts;
        private Game game;

        private Variables Variables => game.Story.Variables;

        [SetUp]
        public void MakeGame()
        {
            files = new MadeUpFiles();
            files.All["maps/room.bsp"] = new MadeUpMap { Things = ROOM }.ToFile();
            files.All["gameflow/room.ape"] = new DialogFile().Switch("1:1", Command.Set("begun", 1)).Bytes();
            files.All["gameflow/cellar.ape"] = new DialogFile()
                .Window("1:5", Record.Last("1:6"))
                .Switch("1:1", Command.Set("cellar", 1), Command.Goto("1:5"))
                .Switch("1:6", Command.Console("gamevar sent 5"), Command.Console("invoke 1:9"))
                .Bytes();
            files.All["graphics/fonts/prochars.pcx"] =
                MadeUpPictures.Pcx(SHEET, SHEET, new byte[SHEET * SHEET], new byte[768]);
            files.All["gameflow/attic.ape"] = new DialogFile()
                .Switch("1:1", Command.Set("found", new Sum("sent", "+", "called")))
                .Switch("1:9", Command.Set("called", 20))
                .Bytes();
            parts = MadeUpParts.Of(files, _ => { });
            game = new Game(parts, null);
            game.Begin(new Story());
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ALevelBeginsWithItsEntryAfterWhatTheOneBeforeHasSent()
        {
            Enter("cellar");
            Assert.That(Variables.Number("cellar"), Is.EqualTo(1));
            Assert.That(game.Story.Open.Find(10005), Is.Not.Negative);

            Enter("attic");

            Assert.That(game.Story.Open.Find(10005), Is.Negative);
            Assert.That(Variables.Number("found"), Is.EqualTo(25), "The lines run when its entries are there.");
        }

        [Test]
        public void AWindowIsSeenAndHoldsTheLeaderUntilItIsClickedAway()
        {
            Enter("cellar");
            game.Frame(new FrameInput(0.01f));
            game.Frame(new FrameInput(0.01f));

            Assert.That(game.Shown.Cutouts, Is.Not.Empty);
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
            Assert.That(game.Holds.Of(Things.Pointer), Is.EqualTo(Holder.Talk));

            var inside = new Vector2(320f, 80f);
            game.Frame(new FrameInput(0.01f, pointerPlace: inside, mouseButtons: 1));
            game.Frame(new FrameInput(0.01f, pointerPlace: inside));
            game.Frame(new FrameInput(0.01f, pointerPlace: inside));

            Assert.That(game.Story.Open.Find(10005), Is.Negative);
            Assert.That(game.Shown.Cutouts, Is.Empty);
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(game.Holds.Of(Things.Pointer), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void AControlGetsTheClickAndThenTheKeysUntilItLetsThemGo()
        {
            files.All["gameflow/shed.ape"] = new DialogFile()
                .Switch("1:1", Command.Line(
                    "CreateAPE2DControl push a 0 0 width=40 height=40 sequence=1:9 gamevar=v returnvalue=4"))
                .Switch("1:9", Command.Set("pressed", new Sum("pressed", "+", "v")))
                .Bytes();
            parts.Keys.Bind("x", "gamevar sent 5");
            Enter("shed");
            game.Frame(new FrameInput(0.01f));
            Assert.That(game.Shown.Cutouts, Is.Not.Empty);

            game.Frame(new FrameInput(0.01f, pointerPlace: new Vector2(20f, 20f), mouseButtons: 1));
            Assert.That(Variables.Number("pressed"), Is.EqualTo(4));
            Assert.That(Press("x"), Is.Zero);
            Press("ENTER");
            Assert.That(Variables.Number("pressed"), Is.EqualTo(8));
            Press("ESCAPE");
            Assert.That(Press("x"), Is.EqualTo(5));

            Enter("attic");
            game.Frame(new FrameInput(0.01f));
            Assert.That(game.Shown.Cutouts, Is.Empty);
        }

        [Test]
        public void TheTimePlayedLosesNothing()
        {
            Enter("attic");
            for (int frame = 0; frame < 640; frame++)
            {
                game.Frame(new FrameInput(1f / 64f));
            }

            Assert.That(game.Story.Played, Is.EqualTo(10_000));
        }

        [Test]
        public void TheOpenWindowOfASaveGoesOn()
        {
            var save = new WrittenSave(new SavedMap()) { MapName = "room" };
            save.Behind.AddRange(new[]
            {
                StoryBlocks.File("cellar"), StoryBlocks.File("room"), StoryBlocks.Numbers(("crabs", 3f)),
                StoryBlocks.Windows((2, 10005)), StoryBlocks.Opened((2, 1000)),
            });
            save.Checksum = WrittenSave.ChecksumOf(parts.Maps.Read("room").ThingsText);
            game.Continue(game.Saves.Read(save.File()));
            WaitForLevel();
            game.Frame(new FrameInput(0.01f));
            game.Frame(new FrameInput(0.01f));

            Assert.That(Variables.Number("crabs"), Is.EqualTo(3));
            Assert.That(Variables.Number("begun"), Is.Zero);
            Assert.That(game.Shown.Cutouts, Is.Not.Empty);
            Assert.That(game.Holds.Of(Things.Pointer), Is.EqualTo(Holder.Talk));

            var inside = new Vector2(320f, 80f);
            game.Frame(new FrameInput(0.01f, pointerPlace: inside, mouseButtons: 1));
            game.Frame(new FrameInput(0.01f, pointerPlace: inside));
            game.Frame(new FrameInput(0.01f, pointerPlace: inside));

            Assert.That(game.Story.Open.Find(10005), Is.Negative);
            Assert.That(Variables.Number("sent"), Is.EqualTo(5), "What comes after the window runs.");
        }

        [Test]
        public void ASaveGoesOnWithoutTheEntryOfItsLevel()
        {
            WrittenSave save = new WrittenSave(new SavedMap()) { MapName = "room" }.With(
                new WrittenEntity(2, "path_corner").At(8f, 16f, 25f));
            save.Checksum = WrittenSave.ChecksumOf(parts.Maps.Read("room").ThingsText);
            game.Continue(game.Saves.Read(save.File()));
            WaitForLevel();
            Assert.That(Variables.Number("begun"), Is.Zero);

            game.EnterMap("room");
            WaitForLevel();
            Assert.That(Variables.Number("begun"), Is.EqualTo(1));
        }

        // One key goes down and up. What the line has sent that one of them is bound to.
        private double Press(string key)
        {
            game.Frame(new FrameInput(0.01f, new[] { new KeyChange(key, true), new KeyChange(key, false) }));
            return Variables.Number("sent");
        }

        private void Enter(string mapName)
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap(mapName));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
                level.Leader = level.Add(new Dictionary<string, string>());
                level.Space = new Spaces().Enter(level);
                return level;
            });
            WaitForLevel();
        }

        private void WaitForLevel()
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
