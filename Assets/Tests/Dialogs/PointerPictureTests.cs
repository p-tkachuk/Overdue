using NUnit.Framework;
using Overdue.Holding;

namespace Overdue.Tests
{
    /// <summary>What the pointer looks like, and who has it, when there are controls.</summary>
    public class PointerPictureTests
    {
        private ControlStage stage;

        [SetUp]
        public void SetUp() => stage = new ControlStage();

        [TestCase("Set2DCursor c.tga", "c.tga")]
        [TestCase("Set2DCursor \"../game/a.tga\"", "a.tga")]
        [TestCase("Set2DCursor c.tga 0", "c.tga")]
        [TestCase("Set2DCursor DEFAULT", ControlStage.POINTER)]
        public void ThePointerGetsAnotherPicture(string line, string picture)
        {
            Begin(line);
            Assert.That(stage.Pointer(), Is.EqualTo(picture));
            stage.Frame(5000);
            Assert.That(stage.Pointer(), Is.EqualTo(picture));
        }

        [Test]
        public void SeveralPicturesFollowEachOther()
        {
            // 1000 / 7 is 142 milliseconds for each, of which 20 are gone. The second number means nothing.
            Begin("Set2DCursor c.tga ../game/a.tga ../game/b.tga 7 32");
            Assert.That(After(121), Is.EqualTo("c.tga"));
            Assert.That(After(2), Is.EqualTo("a.tga"));
            Assert.That(After(140), Is.EqualTo("a.tga"));
            Assert.That(After(2), Is.EqualTo("b.tga"));
            Assert.That(After(142), Is.EqualTo("c.tga"));
            Assert.That(After(142 * 4), Is.EqualTo("a.tga"));
        }

        [Test]
        public void ThePicturesGoOnWhileTheGameStandsStill()
        {
            Begin("Set2DCursor c.tga ../game/a.tga 10");
            stage.Dialogs.Clock.Advance(0.15f, true, true);
            stage.Controls.Frame();
            Assert.That(stage.Pointer(), Is.EqualTo("a.tga"));
        }

        [Test]
        public void ALevelThatIsLeftKeepsThePictureAndANewStoryDoesNot()
        {
            Begin("Set2DCursor c.tga ../game/a.tga 10");
            stage.Controls.Leave();
            Assert.That(After(110), Is.EqualTo("a.tga"));
            stage.Controls.Begin(stage.Dialogs.Run);
            Assert.That(After(110), Is.EqualTo(ControlStage.POINTER));
        }

        [Test]
        public void AControlTakesThePointerWhileItIsPointedAt()
        {
            stage.Start("CreateAPE2DControl push a 0 0");
            stage.Point(300f, 300f);
            Assert.That(stage.WhoHasThePointer, Is.EqualTo(Holder.Walking));
            Assert.That(stage.Pointer(), Is.Empty);
            stage.Point(10f, 10f);
            Assert.That(stage.WhoHasThePointer, Is.EqualTo(Holder.Talk));
            Assert.That(stage.Pointer(), Is.EqualTo(ControlStage.POINTER));
            stage.Point(300f, 300f);
            Assert.That(stage.WhoHasThePointer, Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void WhileAMenuHasThePointerNoControlIsWorked()
        {
            stage.With("2:1", "wave").Start("CreateAPE2DControl push a 0 0 sequence=2:1");
            stage.Dialogs.Holds.Take(Holder.Menu, Things.Pointer);
            stage.Down(10f, 10f);
            Assert.That(stage.Board.PointedAt, Is.Null);
            Assert.That(stage.Dialogs.Taken(), Is.Empty);
        }

        [Test]
        public void AClickOnAControlGoesOnToTheWindow()
        {
            stage.With("2:1", "wave").With("2:3", "nod").WithWindow("2:2", 0, 0, 200, 100)
                .Start("CreateAPE2DControl push a 0 0 sequence=2:1");
            stage.Dialogs.Do("2:2");
            stage.Frame();
            stage.Down(10f, 10f);
            Assert.That(stage.Dialogs.Taken(), Is.EqualTo(new[] { "wave" }));
            Assert.That(stage.Dialogs.Open, Is.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AWindowThatTheButtonClosedIsNotGoneOnFrom(bool isOpenedAnew)
        {
            stage.Dialogs.Level.Switch(
                "2:1", isOpenedAnew ? new[] { Command.Close("2:2"), Command.Gosub("2:2") } : new[] { Command.Close("2:2") });
            stage.With("2:3", "nod").Dialogs.Level.Window(
                "2:2", Record.Place(0, 0, 200, 100), Record.Style("NULL"), Record.Font(ControlStage.FONT),
                Record.Flags(ControlStage.PLAIN), Record.Body("text"), Record.Next("2:3"));
            stage.Start("CreateAPE2DControl push a 0 0 sequence=2:1");
            stage.Dialogs.Do("2:2");
            stage.Frame();
            stage.Down(10f, 10f);
            Assert.That(stage.Dialogs.Open, Has.Length.EqualTo(isOpenedAnew ? 1 : 0));
            Assert.That(stage.Dialogs.Taken(), Is.Empty);
        }

        [Test]
        public void ControlsLieOverAllWindows()
        {
            stage.WithWindow("2:2", 0, 0, 200, 100).Start("CreateAPE2DControl push a 0 0 normal=game/a.tga");
            stage.Dialogs.Do("2:2");
            Assert.That(stage.Frame().Order, Is.EqualTo("text a.tga"));
        }

        [Test]
        public void PicturesThatAreGivenAnewBeginWithTheFirst()
        {
            stage.With("2:2", "Set2DCursor ../game/b.tga c.tga 10");
            Begin("Set2DCursor c.tga ../game/a.tga 10");
            Assert.That(After(90), Is.EqualTo("a.tga"));
            stage.Dialogs.Do("2:2");
            Assert.That(After(20), Is.EqualTo("b.tga"));
        }

        private void Begin(string line)
        {
            stage.WithWindow("2:1", 0, 0, 200, 100).Start(line);
            stage.Dialogs.Do("2:1");
            stage.Point(150f, 90f);
        }

        // The picture after so many milliseconds more.
        private string After(int milliseconds)
        {
            stage.Frame(milliseconds);
            return stage.Pointer();
        }
    }
}
