using System.Linq;
using NUnit.Framework;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>How windows open, stay and close, and what runs as they do.</summary>
    public sealed class DialogWindowTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp() => stage = new DialogStage();

        [Test]
        public void AWindowOpensStepByStep()
        {
            stage.Level
                .Window(
                    "1:1", Record.First("1:3"), Record.Talk("talk", "listen", "ann", "bob", 0, 1),
                    Record.View("near", "ann", "bob"), Record.With("1:2"))
                .Window("1:2", Record.First("1:4"))
                .Switch("1:3", Command.Line("first"))
                .Switch("1:4", Command.Line("other"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "first", "begin 10001", "look 10001", "other" }));
            Assert.That(stage.Open, Is.EqualTo(new[] { 10001, 10002 }));
            Assert.That(stage.IsLeaderTaken, Is.True);
        }

        [Test]
        public void AWindowThatItsFirstEntryClosesGoesOnToOpen()
        {
            stage.Level
                .Window(
                    "1:1", Record.First("1:3"), Record.Talk("talk", "listen", "ann", "bob", 0, 1),
                    Record.View("near", "ann", "bob"), Record.With("1:2"), Record.Last("1:4"))
                .Window("1:2")
                .Switch("1:3", Command.Line("first"), Command.Close("1:1"))
                .Switch("1:4", Command.Line("last"));
            stage.Enter().Do("1:1");

            // As it closed, 1:2 was not open yet.
            Assert.That(stage.Taken(), Is.EqualTo(
                new[] { "first", "end 10001", "look back 10001", "last", "begin 10001", "look 10001" }));
            Assert.That(stage.Open, Is.EqualTo(new[] { 10002 }));
        }

        [Test]
        public void AWindowClosesStepByStep()
        {
            stage.Level
                .Window(
                    "1:1", Record.Last("1:3"), Record.Talk("talk", "listen", "ann", "bob", 0, 1),
                    Record.View("near", "ann", "bob"), Record.With("1:2"))
                .Window("1:2", Record.Last("1:4"))
                .Switch("1:3", Command.Line("last"))
                .Switch("1:4", Command.Line("other"));
            stage.Enter().Do("1:1");
            stage.Taken();

            stage.Run.Close(10001);

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "end 10001", "look back 10001", "last", "other" }));
            Assert.That(stage.Open, Is.Empty);
            Assert.That(stage.IsLeaderTaken, Is.False);
        }

        [Test]
        public void TheLeaderIsTakenBeforeTheFirstEntryRuns()
        {
            bool isTaken = false;
            stage.Level.Window("1:1", Record.First("1:2")).Switch("1:2", Command.Line("look"));
            stage.Enter();
            stage.Commands.Add("look", call => isTaken = stage.IsLeaderTaken);

            stage.Do("1:1");

            Assert.That(isTaken, Is.True);
        }

        [Test]
        public void WhoTalksIsTold()
        {
            stage.Level.Window(
                "1:1", Record.Talk("waves", "nods", "ann", "bob", 1, 0),
                Record.View("near", "ann", "1 2 3", 1, 2, 3, 4, 5, 6, 7, 8, 9, 0, 1, 0));
            stage.Enter().Do("1:1");

            WindowTalk talk = stage.Talks.Single();
            Assert.That(
                new[] { talk.Speaker, talk.SpeakerAnimation, talk.Listener, talk.ListenerAnimation },
                Is.EqualTo(new[] { "ann", "waves", "bob", "nods" }));
            Assert.That(talk.ListenerTurns, Is.True);
            Assert.That(talk.SpeakerTurns, Is.False);
            WindowView view = stage.Views.Single();
            Assert.That(new[] { view.Kind, view.From, view.To }, Is.EqualTo(new[] { "near", "ann", "1 2 3" }));
            Assert.That(
                new[]
                {
                    view.Yaw, view.Pitch, view.Angle, view.Distance, view.Nearest, view.Ahead, view.Speed, view.Lift,
                    view.Lag, view.KeepsClear, view.Restores, view.IsAtOnce,
                },
                Is.EqualTo(new int?[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 0, 1, 0 }));
        }

        [Test]
        public void AViewLeavesOutWhatTheFileDoes()
        {
            stage.Level.Window("1:1", Record.View(null, "ann", null, 90));
            stage.Enter().Do("1:1");

            Assert.That(stage.TalksOfViews.Single(), Is.Null, "Nobody talks.");
            WindowView view = stage.Views.Single();
            Assert.That(view.Kind + view.To, Is.EqualTo(string.Empty));
            Assert.That(view.Yaw, Is.EqualTo(90));
            Assert.That(view.Pitch, Is.Null);
            Assert.That(view.IsAtOnce, Is.Null);
        }

        [TestCase(0u, true, false)]
        [TestCase(8u, false, false)]
        [TestCase(0x10u, true, true)]
        [TestCase(0x20u, false, false)]
        [TestCase(0x20000000u, false, false)]
        [TestCase(0x40000000u, false, false)]
        public void FlagsSayWhetherTheLeaderIsTaken(uint flags, bool isTaken, bool staysSo)
        {
            stage.Level.Window("1:1", Record.Flags(flags));
            stage.Enter().Do("1:1");
            Assert.That(stage.IsLeaderTaken, Is.EqualTo(isTaken));

            stage.Run.Close(10001);
            Assert.That(stage.IsLeaderTaken, Is.EqualTo(staysSo));
        }

        // The first window has closed and has not given him back.
        [TestCase(8u)]
        [TestCase(0x10u)]
        [TestCase(0x20u)]
        [TestCase(0x20000000u)]
        [TestCase(0x40000000u)]
        public void AWindowThatDoesNotTakeHimDoesNotGiveHimBackEither(uint flags)
        {
            stage.Level.Window("1:1", Record.Flags(0x10)).Window("1:2", Record.Flags(flags));
            stage.Enter().Do("1:1");
            stage.Run.Close(10001);
            stage.Do("1:2");

            stage.Run.Close(10002);

            Assert.That(stage.IsLeaderTaken, Is.True);
        }

        [TestCase(0u, 0f, true)]
        [TestCase(8u, 0f, true)]
        [TestCase(0x20u, 1f, true)]
        [TestCase(0x20u, 0f, false)]
        [TestCase(0x20000000u, 0f, false)]
        [TestCase(0x40000000u, 0f, false)]
        public void AnotherWindowCanKeepHim(uint flags, float subtitles, bool keepsHim)
        {
            stage.Set("subtitles", subtitles);
            stage.Level.Window("1:1").Window("1:2", Record.Flags(flags));
            stage.Enter().Do("1:2");
            stage.Do("1:1");

            stage.Run.Close(10001);

            Assert.That(stage.IsLeaderTaken, Is.EqualTo(keepsHim));
        }

        [Test]
        public void AWindowLetsGoOfWhomItDidNotTake()
        {
            stage.Level.Window("1:1");
            stage.Enter().Do("1:1");
            stage.Holds.LetGo(Holder.Talk, Things.Leader);
            stage.Holds.Take(Holder.Talk, Things.Leader);

            stage.Run.Close(10001);

            Assert.That(stage.IsLeaderTaken, Is.False);
        }

        [Test]
        public void TheFirstFreePlaceIsTaken()
        {
            stage.Level.Window("1:1").Window("1:2").Window("1:3").Window("1:4");
            stage.Enter();
            stage.Do("1:1");
            stage.Do("1:2");
            stage.Do("1:3");
            stage.Run.Close(10002);

            stage.Do("1:4");

            Assert.That(stage.Open, Is.EqualTo(new[] { 10001, 10004, 10003 }));
        }

        [Test]
        public void AnOpenWindowBeginsAnewInItsPlace()
        {
            stage.Level.Window("1:1", Record.First("1:3")).Window("1:2").Switch("1:3", Command.Line("first"));
            stage.Enter().Do("1:1");
            stage.Do("1:2");
            stage.Frame(300);

            stage.Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "first", "first" }));
            Assert.That(stage.Open, Is.EqualTo(new[] { 10001, 10002 }));
            Assert.That(stage.Story.Open.Windows[0].Opened, Is.EqualTo(300));
            Assert.That(stage.Story.Open.Windows[1].Opened, Is.EqualTo(0));
        }

        [Test]
        public void WithoutAFreePlaceItsEntryRunsAllTheSame()
        {
            for (int number = 1; number <= OpenDialogs.PLACES; number++)
            {
                stage.Level.Window($"2:{number}");
            }

            stage.Level.Window("1:1", Record.First("1:2")).Switch("1:2", Command.Line("first"));
            stage.Enter();
            for (int number = 1; number <= OpenDialogs.PLACES; number++)
            {
                stage.Do($"2:{number}");
            }

            stage.Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "first" }));
            Assert.That(stage.Open, Has.Length.EqualTo(OpenDialogs.PLACES).And.No.Member(10001));
        }

        [Test]
        public void AWindowThatClosesIsStillThere()
        {
            int[] open = null;
            stage.Level
                .Window("1:1", Record.Last("1:3"))
                .Window("1:2")
                .Switch("1:3", Command.Gosub("1:2"), Command.Line("look"));
            stage.Enter().Do("1:1");
            stage.Commands.Add("look", call => open = stage.Open);

            stage.Run.Close(10001);

            Assert.That(open, Is.EqualTo(new[] { 10001, 10002 }));
            Assert.That(stage.Story.Open.Windows[0].Number, Is.EqualTo(0));
            Assert.That(stage.Story.Open.Windows[1].Number, Is.EqualTo(10002));
        }

        [Test]
        public void AWindowThatOpensItselfAsItClosesIsClosed()
        {
            stage.Level
                .Window("1:1", Record.First("1:2"), Record.Last("1:3"))
                .Switch("1:2", Command.Line("first"))
                .Switch("1:3", Command.Gosub("1:1"));
            stage.Enter().Do("1:1");

            stage.Run.Close(10001);

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "first", "first" }));
            Assert.That(stage.Open, Is.Empty);
        }

        [Test]
        public void ASwitchClosesWindows()
        {
            stage.Level
                .Window("1:1").Window("1:2")
                .Switch("1:3", Command.Close("0:0"), Command.Close("1:$which$"), Command.Close("5:5"));
            stage.Enter().Do("1:1");
            stage.Do("1:2");
            stage.Run.Set("which", 1);

            stage.Do("1:3");

            Assert.That(stage.Open, Is.EqualTo(new[] { 10002 }));
        }

        [Test]
        public void AllAreClosedByTheirPlaces()
        {
            // The first opens one behind the others, which is reached; the second one in the place of the first.
            stage.Level
                .Window("1:1", Record.Last("1:5")).Window("1:2", Record.Last("1:6"))
                .Window("1:3", Record.Last("1:7")).Window("1:4", Record.Last("1:8"))
                .Switch("1:5", Command.Line("one"), Command.Gosub("1:3"))
                .Switch("1:6", Command.Line("two"), Command.Gosub("1:4"))
                .Switch("1:7", Command.Line("three"))
                .Switch("1:8", Command.Line("four"));
            stage.Enter().Do("1:1");
            stage.Do("1:2");

            stage.Run.CloseAll();

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "one", "two", "three" }));
            Assert.That(stage.Open, Is.EqualTo(new[] { 10004 }));
        }

        [Test]
        public void OpenWindowsRunTheirEntryInEveryFrame()
        {
            stage.Level
                .Window("1:1", Record.Always("1:3")).Window("1:2", Record.Always("1:4"))
                .Switch("1:3", Command.Line("one")).Switch("1:4", Command.Line("two"));
            stage.Enter().Do("1:2");
            stage.Do("1:1");
            Assert.That(stage.Taken(), Is.Empty);

            stage.Frame();
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "two", "one" }));
            stage.Run.Close(10002);
            stage.Frame();
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "one" }));
            stage.Frame(0);
            Assert.That(stage.Taken(), Is.Empty, "the time stands still");
        }

        [Test]
        public void AFrameRunsWhatIsThereWhenItGetsThere()
        {
            stage.Level
                .Window("1:1", Record.Always("1:4")).Window("1:2", Record.Always("1:5"))
                .Window("1:3", Record.Always("1:6"))
                .Switch("1:4", Command.Line("one"), Command.Close("1:2"), Command.Gosub("1:3"))
                .Switch("1:5", Command.Line("two")).Switch("1:6", Command.Line("three"));
            stage.Enter().Do("1:1");
            stage.Do("1:2");

            stage.Frame();

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "one", "three" }));
        }
    }
}
