using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What stays and what goes from level to level, and how a save goes on.</summary>
    public sealed class DialogLevelTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp() => stage = new DialogStage();

        [Test]
        public void TheGlobalFilesAreThereFromTheStart()
        {
            stage.Add("gameflow/global00.ape", new DialogFile()
                .Switch("1:1", Command.Line("set up")).Switch("1:2", Command.Line("old")));
            stage.Add("gameflow/global99.ape", new DialogFile().Switch("1:2", Command.Line("new")));
            stage.Begin(new Story());
            Assert.That(stage.Taken(), Is.Empty);

            stage.Run.SetUp();
            stage.Do("1:2");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "set up", "new" }));
            Assert.That(stage.Story.Open.Files, Is.Empty);
        }

        [Test]
        public void WhatIsALevelsGoesWithIt()
        {
            stage.Add("gameflow/global01.ape", new DialogFile().Switch("1:1", Command.Line("lasting")));
            stage.Level.Switch("1:2", Command.Line("own"));
            stage.Enter();
            stage.Run.Set("@here", 1);
            stage.Run.Set("there", 1);
            stage.Run.Set("@here$", "x");
            stage.Run.Set("there$", "x");
            stage.Run.Set("M[1]", 1);
            Assert.That(stage.Story.Open.Files, Is.EqualTo(new[] { DialogStage.LEVEL }));

            stage.Run.Leave();
            stage.Run.Enter("elsewhere");

            Assert.That(stage.Run.Run("1:2"), Is.False);
            Assert.That(stage.Run.Run("1:1"), Is.True);
            Assert.That(stage.Run.Number("@here") + stage.Run.Text("@here$").Length, Is.EqualTo(0.0));
            Assert.That(stage.Run.Number("there") + stage.Run.Number("M[1]"), Is.EqualTo(2.0));
            Assert.That(stage.Run.Text("there$"), Is.EqualTo("x"));
            Assert.That(stage.Run.Text("func_mapname$"), Is.EqualTo("elsewhere"));
            Assert.That(stage.Story.Open.Files, Is.Empty, "elsewhere has no file");
        }

        [Test]
        public void WhatIsReadLaterTakesThePlaceOfWhatWasThere()
        {
            stage.Add("gameflow/global01.ape", new DialogFile()
                .Switch("1:1", Command.Line("old")).Window("1:2", Record.Last("1:1")));
            stage.Level.Window("1:1").Switch("1:3", Command.Read("more$which$"));
            stage.Add("gameflow/more7.ape", new DialogFile().Switch("1:2", Command.Line("new")));
            stage.Enter().Do("1:1");
            Assert.That(stage.Open, Is.EqualTo(new[] { 10001 }), "a window for a switch");
            stage.Do("1:2");
            stage.Run.Set("which", 7);

            stage.Do("1:3");
            Assert.That(stage.Open, Is.EqualTo(new[] { 10001 }), "what was open under the number is gone");
            stage.Do("1:2");
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "new" }));
            Assert.That(stage.Story.Open.Files, Is.EqualTo(new[] { "more7", DialogStage.LEVEL }));

            stage.Run.Leave();
            stage.Run.Enter("elsewhere");
            Assert.That(stage.Run.Run("1:1") || stage.Run.Run("1:2"), Is.False, "the lasting ones do not come back");
        }

        [Test]
        public void AFileIsNamedOnce()
        {
            stage.Add("gameflow/more.ape", new DialogFile().Switch("2:1", Command.Line("more")));
            stage.Add("battle/fight.ape", new DialogFile().Switch("2:2", Command.Line("fight")));
            stage.Level.Switch(
                "1:1", Command.Read("more"), Command.Read("../battle/fight"), Command.Read("MORE"),
                Command.Read("nowhere"), Command.Gosub("2:1"), Command.Gosub("2:2"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "more", "fight" }));
            Assert.That(stage.Story.Open.Files, Is.EqualTo(new[] { "../battle/fight", "more", DialogStage.LEVEL }));
            Assert.That(stage.Log, Is.Empty);
        }

        [Test]
        public void LeavingClosesTheWindows()
        {
            stage.Level
                .Window("1:1", Record.Last("1:3"), Record.Flags(0x10)).Window("1:2")
                .Window("1:4", Record.Last("1:5"))
                .Switch("1:3", Command.Line("last @here")).Switch("1:5", Command.Gosub("1:2"));
            stage.Enter().Do("1:1");
            stage.Do("1:4");
            stage.Run.Set("@here", 5);
            stage.Commands.Add("last", call => stage.Asked.Add($"last {call.Number(0)}"));

            stage.Run.Leave();

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "last 5" }));
            Assert.That(stage.Open, Is.Empty, "also the one that closing opened");
            Assert.That(stage.IsLeaderTaken, Is.False);
        }

        [Test]
        public void TheClockOfTheLevelBeginsAsItIsEntered()
        {
            stage.Story.Played = 700;
            stage.Enter();

            Assert.That(stage.Story.Open.LevelEntered, Is.EqualTo(700));
        }

        [Test]
        public void TheWindowsOfASaveGoOn()
        {
            stage.Add("gameflow/more.ape", new DialogFile()
                .Window("1:1", Record.Body("New"), Record.First("1:3"), Record.Always("1:4"), Record.With("1:2"),
                    Record.Talk("talk", "listen", "ann", "bob", 0, 0))
                .Window("1:2")
                .Switch("1:3", Command.Line("first")).Switch("1:4", Command.Line("always")));
            stage.Add("gameflow/somewhere.ape", new DialogFile()
                .Window("1:1", Record.Body("Old")).Switch("1:5", Command.Line("own")));
            var story = new Story { Played = 900 };
            story.Open.Files.Add("more");
            story.Open.Files.Add("somewhere");
            story.Open.LevelEntered = 100;
            story.Open.Put(3, new OpenWindow(10001, 800));
            story.Open.Put(5, new OpenWindow(10005, 850));

            stage.Begin(story);
            stage.Run.Continue("somewhere");

            Assert.That(stage.Taken(), Is.Empty);
            Assert.That(stage.Open, Is.EqualTo(new[] { 10001 }), "the other one is a switch");
            Assert.That(story.Open.Windows[3].Opened, Is.EqualTo(800));
            Assert.That(stage.Page("1:1").Body, Is.EqualTo("New"), "the newest file is read last");
            Assert.That(stage.IsLeaderTaken, Is.True);
            Assert.That(story.Open.Files, Is.EqualTo(new[] { "more", "somewhere" }));
            Assert.That(stage.Run.Number("func_maptime"), Is.EqualTo(800.0));
            Assert.That(stage.Run.Text("func_mapname$"), Is.EqualTo("somewhere"));
            stage.Frame();
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "always" }));
        }

        [Test]
        public void TheWindowsOfASaveStayWhileTheGlobalFilesAreRead()
        {
            stage.Add("gameflow/global00.ape", new DialogFile().Window("1:1", Record.Body("Old")));
            stage.Add("gameflow/global01.ape", new DialogFile().Window("1:1", Record.Body("New")));
            var story = new Story();
            story.Open.Put(2, new OpenWindow(10001, 5));

            stage.Begin(story);
            stage.Run.Continue("somewhere");

            Assert.That(story.Open.Windows[2].Number, Is.EqualTo(10001));
            Assert.That(stage.Page("1:1").Body, Is.EqualTo("New"));
        }

        [Test]
        public void AWindowOfASaveThatTakesNobodyDoesNot()
        {
            stage.Add("gameflow/somewhere.ape", new DialogFile().Window("1:1", Record.Flags(0x40000000)));
            var story = new Story();
            story.Open.Files.Add("somewhere");
            story.Open.Put(0, new OpenWindow(10001, 0));

            stage.Begin(story);
            stage.Run.Continue("somewhere");

            Assert.That(stage.Holds.Of(Things.Leader), Is.Not.EqualTo(Holder.Talk));
            Assert.That(stage.Open, Is.EqualTo(new[] { 10001 }));
        }

        [Test]
        public void AnotherStoryBeginsAnew()
        {
            stage.Level.Window("1:1").Switch("1:2", Command.Line("own"));
            stage.Enter().Do("1:1");
            Story before = stage.Story;

            stage.Begin(new Story());
            stage.ConsoleCommands.Say("gamevar", "x", "5");

            Assert.That(stage.Run.Run("1:2"), Is.False);
            Assert.That(stage.Run.Pages(), Is.Empty);
            Assert.That(stage.Run.Number("x"), Is.EqualTo(5.0));
            Assert.That(before.Variables.Number("x"), Is.EqualTo(0.0));
            Assert.That(before.Open.Find(10001), Is.EqualTo(0), "the one before is left as it is");
        }

        [Test]
        public void ABrokenFileIsToldOnceAndHasNothing()
        {
            byte[] whole = new DialogFile()
                .Switch("1:1", Command.Line("one")).Switch("1:2", Command.Line("two")).Bytes();
            byte[] otherHead = whole.ToArray();
            otherHead[0]++;
            int name = 0;
            foreach (byte[] broken in new[]
            {
                whole.Take(whole.Length / 2).ToArray(), whole.Take(whole.Length - 5).ToArray(), otherHead,
                Array.Empty<byte>(),
            })
            {
                stage.Add($"gameflow/broken{++name}.ape", broken);
            }

            stage.Level.Switch(
                "2:1", Command.Set("n", 0),
                Command.While(new Sum("n", "<", 4), Command.Set("n", new Sum("n", "+", 1)), Command.Read("broken$n$")));
            stage.Enter().Do("2:1");
            stage.Do("2:1");

            Assert.That(stage.Run.Run("1:1") || stage.Run.Run("1:2"), Is.False);
            Assert.That(stage.Log, Has.Count.EqualTo(name));
            Assert.That(stage.Log[0], Does.Contain("broken1"));
            Assert.That(stage.Story.Open.Files, Is.EqualTo(new[] { DialogStage.LEVEL }));
        }

        [Test]
        public void RecordsThatNobodyNeedsAreSteppedOver()
        {
            stage.Level.Window(
                "1:1", Record.Text('A', "x"), Record.Text('N', "y"), Record.Text('S', "z"), Record.Body("Here"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Page("1:1").Body, Is.EqualTo("Here"));
        }

        [Test]
        public void LettersAreThoseOfWesternEurope()
        {
            stage.Level.Window("1:1", Record.Body("Caf\u00e9 \u00bf"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Page("1:1").Body, Is.EqualTo("Caf\u00e9 \u00bf"));
        }
    }
}
