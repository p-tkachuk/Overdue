using System.Linq;
using NUnit.Framework;
using Overdue.Dialogs;
using Overdue.Holding;

namespace Overdue.Tests
{
    /// <summary>Who has the pointer while windows are open, and what it looks like.</summary>
    public sealed class WindowPointerTests
    {
        private WindowStage stage;

        [SetUp]
        public void SetUp() => stage = new WindowStage();

        [TestCase(WindowTraits.None, true)]
        [TestCase(WindowTraits.Backdrop, true)]
        [TestCase(WindowTraits.Aside, false)]
        [TestCase(WindowTraits.Subtitle, false)]
        public void AWindowBringsThePointer(WindowTraits traits, bool hasPointer)
        {
            stage.HasSubtitles = true;
            stage.Add(1, "Body").Traits = traits;
            stage.Point(70.5f, 80f);

            Assert.That(stage.Holds.Of(Things.Pointer), Is.EqualTo(hasPointer ? Holder.Talk : Holder.Walking));
            Assert.That(Pointer(), hasPointer ? Is.EqualTo(new[] { "mouse_cursor 70.5 80 102.5 112" }) : Is.Empty);
        }

        [Test]
        public void ThePointerGoesWithTheLastWindow()
        {
            stage.Add(1, "Body");
            stage.Frame();
            stage.Open.Clear();
            stage.Frame();

            Assert.That(stage.Holds.Of(Things.Pointer), Is.EqualTo(Holder.Walking));
            Assert.That(Pointer(), Is.Empty);
        }

        [Test]
        public void WithoutThePointerASubtitleTakesNoClick()
        {
            stage.HasSubtitles = true;
            stage.Add(1, "Body").Traits = WindowTraits.Subtitle;
            stage.Frame();
            stage.Click(200f, 60f);

            Assert.That(stage.Asked, Is.Empty);
        }

        [TestCase(Holder.Menu)]
        [TestCase(Holder.Tool)]
        public void AMenuHasThePointerBeforeTheWindows(Holder holder)
        {
            stage.Add(1, "Body", "Yes");
            stage.Frame();
            stage.Holds.Take(holder, Things.Pointer);
            Assert.That(stage.Point(200f, 60f).Rows.Last(), Does.StartWith("176,60 " + WindowStage.MARK));
            Assert.That(Pointer(), Is.Empty);
            stage.Pointer.Buttons = 1;
            stage.Frame();
            stage.Holds.LetGo(holder, Things.Pointer);
            stage.Frame();
            Assert.That(stage.Asked, Is.Empty, "the button went down while it was the menu's");

            stage.Pointer.Buttons = 0;
            stage.Frame();
            stage.Click(200f, 60f);
            Assert.That(stage.Asked, Has.Count.EqualTo(1));
        }

        [TestCase(Holder.Battle)]
        [TestCase(Holder.Scene)]
        public void ABattleAndASceneLeaveItToTheWindows(Holder holder)
        {
            stage.Holds.Take(holder, Things.Pointer);
            stage.Add(1, "Body");
            stage.Frame();
            stage.Click(200f, 60f);

            Assert.That(stage.Asked, Is.EqualTo(new[] { "go on 1" }));
            Assert.That(Pointer(), Has.Length.EqualTo(1));
        }

        [Test]
        public void ThePointerCanHaveAnotherPicture()
        {
            stage.Shelf.Add("signs/hand.pcx", 10, 20);
            stage.Add(1, "Body");
            stage.Point(70f, 80f);

            stage.Windows.PointerPicture = "signs/hand.pcx";
            Assert.That(Pointer(), Is.EqualTo(new[] { "hand.pcx 70 80 80 100" }));
            stage.Windows.PointerPicture = "nowhere.pcx";
            Assert.That(Pointer(), Is.EqualTo(new[] { "mouse_cursor 70 80 102 112" }));
            stage.Windows.PointerPicture = string.Empty;
            Assert.That(Pointer(), Is.EqualTo(new[] { "mouse_cursor 70 80 102 112" }));
        }

        [Test]
        public void ThePointerIsSeenBesideTheScreenAndAWindowIsNot()
        {
            stage.Add(1, "Body");
            stage.Point(-40f, 80f);
            var painted = new Painted(stage.Shelf);
            stage.Windows.Paint(painted.Cutouts);
            int windows = painted.Cutouts.Count;
            stage.Windows.PaintPointer(painted.Cutouts);

            Assert.That(painted.Cutouts, Has.Count.EqualTo(windows + 1));
            Assert.That(painted.Cutouts.Take(windows).Any(one => one.IsFree), Is.False);
            Assert.That(painted.Cutouts[windows].IsFree);
            Assert.That(painted.Cutouts[windows].First.Place.X, Is.EqualTo(-40f));
        }

        private string[] Pointer()
        {
            var painted = new Painted(stage.Shelf);
            stage.Windows.PaintPointer(painted.Cutouts);
            return painted.Things;
        }
    }
}
