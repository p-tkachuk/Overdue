using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>What buttons and bars of progress look like.</summary>
    public class ControlLookTests
    {
        private BoardStage stage;

        [SetUp]
        public void SetUp() => stage = new BoardStage();

        [Test]
        public void AButtonWithoutAPictureIsABox()
        {
            stage.Button("a", 10, 20, 40, 30);
            Assert.That(stage.Frame().Boxes, Is.EquivalentTo(new[]
            {
                "11 20 49 21: 0 240 255 191", "11 49 49 50: 0 240 255 191", "10 21 11 49: 0 240 255 191",
                "49 21 50 49: 0 240 255 191", "11 21 49 49: 0 48 63 191",
            }));
        }

        [Test]
        public void ABoxHasAThickEdgeWithTheKeys()
        {
            stage.Board.WithKeys = stage.Button("a", 10, 20, 40, 30);
            Assert.That(stage.Frame().Boxes, Is.EquivalentTo(new[]
            {
                "12 20 48 22: 0 240 255 191", "12 48 48 50: 0 240 255 191", "10 21 12 49: 0 240 255 191",
                "48 21 50 49: 0 240 255 191", "12 22 48 48: 0 112 127 191",
            }));
        }

        [Test]
        public void ABoxShowsWhetherItIsPointedAtOrPressedOrDim()
        {
            PushButton button = stage.Button("a", 10, 20, 40, 30);
            button.NeverHasKeys = true;
            Assert.That(Colors(stage.Point(20f, 30f)), Is.EqualTo("0 240 255 255, 0 112 127 191"));
            Assert.That(Colors(stage.Down(20f, 30f)), Is.EqualTo("0 240 255 191, 0 0 96 191"));
            button.IsDim = true;
            Assert.That(Colors(stage.Paint()), Is.EqualTo("0 240 255 191, 0 0 96 191"));
            Assert.That(Colors(stage.Frame(150)), Is.EqualTo("107 165 107 191, 0 48 63 191"));
        }

        [Test]
        public void AButtonLooksPressedForATenthOfASecond()
        {
            PushButton button = Pictured();
            button.PressedPicture = "game/pressed.tga";
            Assert.That(stage.Down(20f, 30f).Order, Is.EqualTo("pressed.tga"));
            Assert.That(stage.Frame(60).Order, Is.EqualTo("pressed.tga"));

            // The button of the mouse is still down.
            Assert.That(stage.Frame(60).Order, Is.EqualTo("up.tga"));
        }

        [Test]
        public void OnlyTheLastButtonLooksPressed()
        {
            Pictured().PressedPicture = "game/pressed.tga";
            PushButton other = stage.Button("b", 100, 20, 40, 30);
            other.Picture = "game/bright.tga";
            stage.Down(20f, 30f);
            stage.Up();
            Assert.That(stage.Down(110f, 30f).Order, Is.EqualTo("bright.tga up.tga"));
        }

        [Test]
        public void TheTimeOfALookIsTheRealOne()
        {
            PushButton button = Pictured();
            button.PressedPicture = "game/pressed.tga";
            stage.Down(20f, 30f);
            stage.Clock.Advance(0.5f, true, true);
            stage.Board.Frame(true);
            Assert.That(stage.Paint().Order, Is.EqualTo("up.tga"));
        }

        [Test]
        public void APictureHasItsOwnSize()
        {
            Pictured();
            Assert.That(stage.Frame().Things, Is.EqualTo(new[] { "up.tga 10 20 34 32" }));
        }

        [Test]
        public void ABrightPictureIsForThePointerAndForTheKeys()
        {
            PushButton button = Pictured();
            button.BrightPicture = "game/bright.tga";
            Assert.That(stage.Point(20f, 30f).Order, Is.EqualTo("bright.tga"));
            Assert.That(stage.Point(200f, 30f).Order, Is.EqualTo("up.tga"));
            stage.Board.WithKeys = button;
            Assert.That(stage.Frame().Order, Is.EqualTo("bright.tga"));
            button.IsDim = true;
            Assert.That(stage.Frame().Order, Is.EqualTo("up.tga"));
        }

        [Test]
        public void AMissingPictureIsReplacedByTheUsualOneAndThatByABox()
        {
            PushButton button = Pictured();
            button.BrightPicture = "game/nowhere.tga";
            Assert.That(stage.Point(20f, 30f).Order, Is.EqualTo("up.tga"));
            button.BrightPicture = "game/bright.tga";
            button.Picture = "game/nowhere.tga";
            Assert.That(stage.Frame().Order, Is.EqualTo("box"));
        }

        [Test]
        public void ATextIsInTheMiddleInWholePixels()
        {
            PushButton button = stage.Button("a", 10, 20, 41, 31);
            button.Text = "abc";

            // Three letters go 18, half of 41 is 20, and half of the font's height 4.
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "21,31 abc" }));
        }

        [Test]
        public void EachHalfOfATextIsWholeByItself()
        {
            stage.Shelf.AddFont("odd", 6, 9);
            PushButton button = stage.Button("a", 10, 20, 40, 30);
            button.Font = "odd";
            button.Text = "abc";

            // Three letters go 21: 20 less 10. The font is 9 high: 15 less 4.
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "20,31 abc" }));
        }

        [Test]
        public void TheKeysCountMoreThanThePointer()
        {
            stage.Button("a", 10, 20, 40, 30);
            stage.Down(20f, 30f);
            Assert.That(stage.Frame(150).Boxes, Does.Contain("12 20 48 22: 0 240 255 191"));
        }

        [Test]
        public void ATextIsFaintOrBright()
        {
            PushButton button = Pictured();
            button.Text = "abc";
            Assert.That(ColorOfText(stage.Frame()), Is.EqualTo("255 255 255 255"));
            Assert.That(ColorOfText(stage.Point(20f, 30f)), Is.EqualTo("255 216.8 102 255"));
            Assert.That(ColorOfText(stage.Down(20f, 30f)), Is.EqualTo("255 255 255 76.5"));
            stage.Pointer.Buttons = 0;
            stage.Point(200f, 200f);
            Assert.That(ColorOfText(stage.Frame(150)), Is.EqualTo("255 216.8 102 255"), "with the keys");
            button.IsDim = true;
            Assert.That(ColorOfText(stage.Frame()), Is.EqualTo("255 255 255 76.5"));
        }

        [Test]
        public void ADimBoxLiesOverItsText()
        {
            PushButton button = stage.Button("a", 10, 20, 40, 30);
            button.Text = "abc";
            Assert.That(stage.Frame().Order, Is.EqualTo("box text"));
            button.IsDim = true;
            Assert.That(stage.Frame().Order, Is.EqualTo("text box"));
        }

        [Test]
        public void AnUnseenOnePaintsNothing()
        {
            PushButton button = Pictured();
            button.Text = "abc";
            button.IsUnseen = true;
            stage.Box(9).IsUnseen = true;
            stage.Board.Add(new ProgressBar(10, 10) { IsUnseen = true });
            Assert.That(stage.Point(20f, 30f).Cutouts, Is.Empty);
        }

        [Test]
        public void ABarFillsUpInItsFrame()
        {
            stage.Board.Add(new ProgressBar(100, 50) { Width = 90, Height = 13, Percent = 35, Font = BoardStage.FONT });
            Painted painted = stage.Frame();
            Assert.That(painted.Boxes.Take(5), Is.EquivalentTo(new[]
            {
                "100 49 191 50: 107 165 107 255", "100 63 191 64: 107 165 107 255", "99 50 100 63: 107 165 107 255",
                "191 50 192 63: 107 165 107 255", "100 50 191 63: 0 48 63 191",
            }));

            // 35 of 100 parts of 90 are 31.5.
            Assert.That(painted.Boxes.Skip(5), Is.EqualTo(new[] { "100 50 131 63: 0 112 127 191" }));
            Assert.That(painted.Rows, Is.EqualTo(new[] { "133,52 35%" }));
            Assert.That(painted.Order, Is.EqualTo("box text"));
        }

        [Test]
        public void AnEmptyBarHasNothingInItsFrame()
        {
            stage.Board.Add(new ProgressBar(100, 50) { Font = BoardStage.FONT });
            Painted painted = stage.Frame();
            Assert.That(painted.Boxes, Has.Length.EqualTo(5));
            Assert.That(string.Concat(painted.Rows), Does.EndWith(" 0%"));
        }

        private static string ColorOfText(Painted painted) => Painted.ColorOf(painted.Letter('a').First);

        // Those of the edge and of the inside.
        private static string Colors(Painted painted) =>
            string.Join(", ", painted.Boxes.Select(one => one.Substring(one.IndexOf(':') + 2)).Distinct());

        private PushButton Pictured()
        {
            PushButton button = stage.Button("a", 10, 20, 40, 30);
            button.Picture = "game/up.tga";
            return button;
        }
    }
}
