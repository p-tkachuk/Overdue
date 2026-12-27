using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>What buttons of menus have that those of dialogs do not.</summary>
    public sealed class ButtonDressTests
    {
        private static readonly Vector4 CYAN = new Vector4(0f, 240f, 255f, 255f) / 255f;

        private BoardStage stage;
        private PushButton button;

        [SetUp]
        public void SetUp()
        {
            stage = new BoardStage();
            stage.Shelf.Add("game/dim.tga", 24, 12);
            button = stage.Button("a", 10, 20, 40, 30);
            button.Picture = "game/up.tga";
            button.BrightPicture = "game/bright.tga";
            button.PressedPicture = "game/pressed.tga";
            button.DimPicture = "game/dim.tga";
        }

        [Test]
        public void ADimOneHasAPictureOfItsOwn()
        {
            button.IsDim = true;
            Assert.That(stage.Frame().Order, Is.EqualTo("dim.tga"));
            button.DimPicture = "game/nowhere.tga";
            Assert.That(stage.Frame().Order, Is.EqualTo("up.tga"));
            (button.DimPicture, button.Picture) = ("game/dim.tga", null);
            Assert.That(stage.Frame().Order, Is.EqualTo("box"));
        }

        [Test]
        public void ItsPicturesCanBeStretched()
        {
            button.IsStretched = true;
            Assert.That(stage.Frame().Things, Is.EqualTo(new[] { "up.tga 10 20 50 50" }));
            Assert.That(Painted.Part(stage.Paint().Cutouts[0]), Is.EqualTo("0 0 24 12"));
            Assert.That(stage.Point(20f, 30f).Things, Is.EqualTo(new[] { "bright.tga 10 20 50 50" }));
            Assert.That(stage.Down(20f, 30f).Things, Is.EqualTo(new[] { "pressed.tga 10 20 50 50" }));
        }

        [Test]
        public void ItCanBeOnlyAText()
        {
            button.HasBack = false;
            button.Text = "abc";
            Assert.That(stage.Frame().Order, Is.EqualTo("text"));
            button.Picture = null;
            Assert.That(stage.Point(20f, 30f).Order, Is.EqualTo("text"));
            button.IsDim = true;
            Assert.That(stage.Frame().Order, Is.EqualTo("text"));
        }

        [Test]
        public void ItsTextCanBeBroken()
        {
            button.Text = "abc def";
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "8,31 abcdef" }));
            button.IsWrapped = true;

            // Two lines of 9 in a height of 30.
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "21,26 abc", "21,35 def" }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ItsTextHasAColorOfItsOwn(bool isWrapped)
        {
            button.Text = "abc";
            button.IsWrapped = isWrapped;
            button.TextColor = CYAN;
            button.NeverHasKeys = true;
            Assert.That(ColorOfText(stage.Frame()), Is.EqualTo("0 240 255 255"));
            Assert.That(ColorOfText(stage.Point(20f, 30f)), Is.EqualTo("255 255 255 255"));
            Assert.That(ColorOfText(stage.Down(20f, 30f)), Is.EqualTo("0 240 255 76.5"));
            Assert.That(ColorOfText(stage.Frame(150)), Is.EqualTo("255 255 255 255"));
            button.IsDim = true;
            Assert.That(ColorOfText(stage.Frame()), Is.EqualTo("0 240 255 76.5"));
            button.TextColor = null;
            Assert.That(ColorOfText(stage.Frame()), Is.EqualTo("255 255 255 76.5"));
        }

        private static string ColorOfText(Painted painted) => Painted.ColorOf(painted.Letter('a').First);
    }
}
