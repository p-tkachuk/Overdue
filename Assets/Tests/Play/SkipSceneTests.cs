using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The player holds a key to skip a scene, if he has chosen that he can.</summary>
    public sealed class SkipSceneTests
    {
        private const string KEY = "ESCAPE";
        private const float FRAME = 0.0625f;
        private const float HOLD = 2f;

        // Nobody sees the way back from a skipped scene, but what follows it waits until that is over.
        private const float WAY_BACK = 1.5f;

        private MadeUpFiles files;
        private Choices choices;
        private Parts parts;
        private Game game;

        // How many of the two scenes, which follow each other, are over.
        private int Over => (int)game.Story.Variables.Number("over");

        [SetUp]
        public void MakeGame()
        {
            files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = Room();
            files.All["scripts/long.s"] = new ScriptText()
                .Stands(0, Vector3.Zero).Stands(1, Vector3.UnitX).Camera((0f, 0)).Lasts(60f).ToBytes();
            choices = new Choices { CanSkipScenes = true };
            parts = MadeUpParts.Of(files, _ => { }, choices: choices);
            game = new Game(parts, null);
            game.Begin(new Story());
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ItTakesTwoSecondsAndABarSaysHowFarItIs()
        {
            Enter();
            Pass(HOLD);
            Assert.That((Over, Bars().Length), Is.EqualTo((0, 0)));

            Frame(new KeyChange(KEY, true));
            Pass(HOLD / 2f - FRAME);
            Assert.That(Over, Is.Zero);
            Cutout[] bars = Bars();
            Assert.That(bars, Has.Length.EqualTo(2));
            Assert.That(Width(bars[1]) / Width(bars[0]), Is.EqualTo(0.5f).Within(0.001f));

            Pass(HOLD / 2f);
            Assert.That(Bars(), Is.Empty);
            Pass(WAY_BACK);
            Assert.That(Over, Is.EqualTo(1));
        }

        [Test]
        public void TheBarBelongsToTheRightSideOfTheWindow()
        {
            Enter();
            Frame(new KeyChange(KEY, true));
            Assert.That(
                Bars().Select(one => one.Sides), Is.EqualTo(new[] { WindowSides.Right, WindowSides.Right }));
        }

        [Test]
        public void EachSceneTakesAHoldOfItsOwn()
        {
            Enter();
            Frame(new KeyChange(KEY, true));
            Pass(HOLD * 3f);
            Assert.That(Over, Is.EqualTo(1));

            Frame(new KeyChange(KEY, false));
            Frame(new KeyChange(KEY, true));
            Pass(HOLD + WAY_BACK);
            Assert.That(Over, Is.EqualTo(2));
        }

        [Test]
        public void AKeyThatIsLetGoTooSoonBeginsAnew()
        {
            Enter();
            for (int time = 0; time < 3; time++)
            {
                Frame(new KeyChange(KEY, true));
                Pass(HOLD * 0.75f);
                Frame(new KeyChange(KEY, false));
                Assert.That((Over, Bars().Length), Is.EqualTo((0, 0)));
            }
        }

        [Test]
        public void AStallCountsAsOneFrame()
        {
            Enter();
            game.Frame(new FrameInput(HOLD * 2f, new[] { new KeyChange(KEY, true) }));
            Assert.That(Over, Is.Zero);
        }

        [Test]
        public void NobodySkipsWhoHasNotChosenIt()
        {
            choices.CanSkipScenes = false;
            Assert.That(OverAfterAHold(), Is.Zero);
        }

        [Test]
        public void AStoryThatHasBoundKeysOfItsOwnKeepsThem()
        {
            Enter();
            parts.Keys.Push();
            Frame(new KeyChange(KEY, true));
            Pass(HOLD + WAY_BACK);
            Assert.That(Over, Is.Zero);

            parts.Keys.Remove(1);
            Pass(HOLD + WAY_BACK);
            Assert.That(Over, Is.EqualTo(1));
        }

        [TestCase("UI_FillRect 0 0 10 10 1 1 1 1")]
        [TestCase("DrawPic none 0 0")]
        public void AGameThatDialogsDrawOverASceneIsPlayed(string line)
        {
            files.All["gameflow/room.ape"] = Room(Command.Goto("1:4"), new DialogFile()
                .Window("1:4", Record.Always("1:5")).Switch("1:5", Command.Line(line)));
            Assert.That(OverAfterAHold(), Is.Zero);
        }

        [Test]
        public void WithoutASceneNothingIsSeen()
        {
            files.All["gameflow/room.ape"] = new DialogFile().Switch("1:1", Command.Set("over", 0)).Bytes();
            Enter();
            Frame(new KeyChange(KEY, true));
            Pass(HOLD / 2f);
            Assert.That(Bars(), Is.Empty);
        }

        private static byte[] Room() => Room(Command.Set("beside", 1), new DialogFile());

        private static byte[] Room(Command beside, DialogFile with) => with
            .Switch("1:1", Command.Scene("long 0 1:2"), beside)
            .Switch("1:2", Command.Set("over", 1), Command.Scene("long 0 1:3"))
            .Switch("1:3", Command.Set("over", 2)).Bytes();

        private static float Width(Cutout one) => one.Third.Place.X - one.First.Place.X;

        private int OverAfterAHold()
        {
            Enter();
            Frame(new KeyChange(KEY, true));
            Pass(HOLD + WAY_BACK);
            Assert.That(game.Holds.Of(Things.View), Is.EqualTo(Holder.Scene));
            return Over;
        }

        private Cutout[] Bars() =>
            game.Shown.Cutouts.Where(one => one.Picture == null && one.First.Place.Y > 400f).ToArray();

        private void Frame(params KeyChange[] keys) => game.Frame(new FrameInput(FRAME, keys));

        private void Pass(float seconds)
        {
            for (float passed = 0f; passed < seconds; passed += FRAME)
            {
                Frame();
            }
        }

        private void Enter()
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("room"));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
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
