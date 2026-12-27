using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>Controls that move, and controls that are hidden.</summary>
    public sealed class ControlPlaceTests
    {
        private BoardStage stage;

        [SetUp]
        public void SetUp() => stage = new BoardStage();

        [Test]
        public void AControlGoesWithItsPlace()
        {
            PushButton button = stage.Button("a", 10, 20, 40, 30);
            button.Text = "abc";
            (button.X, button.Y) = (200, 120);
            Assert.That(stage.Point(20f, 30f).Rows, Is.EqualTo(new[] { "211,131 abc" }));
            Assert.That(stage.Board.PointedAt, Is.Null);
            stage.Point(210f, 130f);
            Assert.That(stage.Board.PointedAt, Is.EqualTo(button));
        }

        [Test]
        public void ABoxGoesWithItsBar()
        {
            TextBox box = stage.Box(20);
            box.X = 300;
            stage.Click(170f, 100f);
            Assert.That(box.Top, Is.Zero);
            stage.Click(370f, 100f);
            Assert.That(box.Top, Is.EqualTo(1));
            Assert.That(Painted.Place(stage.Paint().Of("upbtn.tga")), Is.EqualTo("364 50 380 66"));
        }

        [Test]
        public void AHiddenOneIsNotThere()
        {
            stage.Button("hidden", 10, 10, 50, 50).IsHidden = true;
            stage.Button("under", 10, 10, 50, 50);
            stage.Box(9).IsHidden = true;
            stage.Pick(9).IsHidden = true;
            stage.ListBox(9).IsHidden = true;
            stage.Field("abc").IsHidden = true;
            stage.Board.Add(new ProgressBar(300, 10) { IsHidden = true });
            stage.Click(20f, 20f);
            Assert.That(stage.Taken(), Is.EqualTo("under clicked, under released"));
            stage.Click(120f, 60f);
            Assert.That(stage.Taken(), Is.Empty);
            Assert.That(stage.Board.PointedAt, Is.Null);
            Assert.That(stage.Paint().Cutouts, Has.Count.EqualTo(5));
        }

        [Test]
        public void AHiddenOneLosesTheKeys()
        {
            PushButton button = stage.Button("a", 10, 10, 50, 50);
            stage.Board.WithKeys = button;
            button.IsHidden = true;
            Assert.That(stage.Board.WithKeys, Is.Null);
            Assert.That(stage.Board.Press("ENTER"), Is.False);
            Assert.That(stage.Board.Type('a'), Is.False);
            stage.Frame();
            button.IsHidden = false;
            Assert.That(stage.Board.WithKeys, Is.Null);
            button.IsHidden = true;
            stage.Board.WithKeys = button;
            Assert.That(stage.Board.WithKeys, Is.Null);
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void TabPassesOverAHiddenOne()
        {
            PushButton[] buttons = Enumerable.Range(0, 3).Select(at => stage.Button("a", at * 60, 0, 50, 50)).ToArray();
            stage.Board.WithKeys = buttons[2];
            buttons[1].IsHidden = true;
            stage.Board.Press("TAB");
            Assert.That(stage.Board.WithKeys, Is.EqualTo(buttons[0]));
        }

        [Test]
        public void ASliderThatIsHiddenIsLetGo()
        {
            TextBox box = stage.Box(35);
            stage.Down(170f, 70f);
            stage.Point(170f, 75f);
            Assert.That(box.Top, Is.EqualTo(10));
            box.IsHidden = true;
            stage.Point(170f, 80f);
            Assert.That(box.Top, Is.EqualTo(10));
        }
    }
}
