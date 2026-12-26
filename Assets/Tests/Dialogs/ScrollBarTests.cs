using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>
    /// The scroll bar of a box from 100, 50 to 180, 110, which shows five lines. The bar begins at 164. Its slider goes
    /// from 64 to 79, and the lower arrow stands at 93.
    /// </summary>
    public class ScrollBarTests
    {
        private const float ON_BAR = 170f;

        private BoardStage stage;

        [SetUp]
        public void SetUp() => stage = new BoardStage();

        [Test]
        public void ThereIsABarWhenThereAreMoreLinesThanRows()
        {
            stage.Box(5);
            Assert.That(stage.Frame().Things, Is.Empty);
            Assert.That(stage.Frame().Boxes, Is.Empty);
        }

        [Test]
        public void ABarHasATrackASliderAndTwoArrows()
        {
            stage.Box(6);
            Painted painted = stage.Frame();
            Assert.That(painted.Things.Where(one => !one.StartsWith("box")), Is.EqualTo(new[]
            {
                "slider.tga 164 64 180 80", "upbtn.tga 164 50 180 66", "downbtn.tga 164 93 180 109",
            }));
            Assert.That(painted.Boxes, Is.EquivalentTo(new[]
            {
                "165 64 179 65: 0 240 255 255", "165 108 179 109: 0 240 255 255", "164 65 165 108: 0 240 255 255",
                "179 65 180 108: 0 240 255 255", "165 65 179 108: 0 48 63 255",
            }));
        }

        [TestCase(0, 64)]
        [TestCase(1, 67)]
        [TestCase(2, 71)]
        [TestCase(4, 79)]
        public void TheSliderStandsWhereTheLinesAre(int top, int slider)
        {
            stage.Box(9).Top = top;
            Assert.That(Places(stage.Frame(), "slider.tga"), Is.EqualTo($"164 {slider} 180 {slider + 16}"));
        }

        [Test]
        public void WhatIsPointedAtIsLit()
        {
            stage.Box(9);
            Assert.That(Names(stage.Point(ON_BAR, 55f)), Is.EqualTo("slider upbtnb downbtn"));
            Assert.That(Names(stage.Point(ON_BAR, 70f)), Is.EqualTo("sliderb upbtn downbtn"));
            Assert.That(Names(stage.Point(ON_BAR, 85f)), Is.EqualTo("slider upbtn downbtn"));
            Assert.That(Names(stage.Point(ON_BAR, 100f)), Is.EqualTo("slider upbtn downbtnb"));
            Assert.That(Names(stage.Point(150f, 55f)), Is.EqualTo("slider upbtn downbtn"));
        }

        [Test]
        public void ASliderIsLitAsSoonAsThePointerIsOnIt()
        {
            // Also with the button down that went down on something else.
            stage.Box(9);
            stage.Down(ON_BAR, 55f);
            Assert.That(Names(stage.Point(ON_BAR, 70f)), Is.EqualTo("sliderb upbtn downbtn"));
        }

        [Test]
        public void AnArrowIsPressedWhileTheButtonIsHeldOnIt()
        {
            stage.Box(9);
            Assert.That(Names(stage.Down(ON_BAR, 55f)), Is.EqualTo("slider upbtnp downbtn"));
            Assert.That(Names(stage.Frame(500)), Is.EqualTo("slider upbtnp downbtn"));
            Assert.That(Names(stage.Up()), Is.EqualTo("slider upbtnb downbtn"));
            Assert.That(Names(stage.Down(ON_BAR, 100f)), Is.EqualTo("slider upbtn downbtnp"));
        }

        [TestCase(5, 63f, 4)]
        [TestCase(5, 94f, 6)]
        [TestCase(0, 55f, 0)]
        [TestCase(15, 100f, 15)]
        [TestCase(5, 65f, 1)]
        [TestCase(5, 90f, 9)]
        [TestCase(2, 64f, 0)]
        [TestCase(12, 93f, 15)]
        public void AClickOnTheBarScrolls(int top, float y, int then)
        {
            TextBox box = stage.Box(20);
            box.Top = top;
            stage.Click(ON_BAR, y);
            Assert.That(box.Top, Is.EqualTo(then));
        }

        [TestCase(164f, 1)]
        [TestCase(178f, 1)]
        [TestCase(163f, 0)]
        [TestCase(179f, 0)]
        public void TheBarIsAsWideAsItsPictures(float x, int then)
        {
            TextBox box = stage.Box(20);
            stage.Click(x, 100f);
            Assert.That(box.Top, Is.EqualTo(then));
            Assert.That(stage.Board.WithKeys, Is.EqualTo(box));
        }

        [Test]
        public void ABoxThatNeverHasTheKeysScrollsAllTheSame()
        {
            TextBox box = stage.Box(20);
            box.NeverHasKeys = true;
            stage.Click(ON_BAR, 100f);
            Assert.That(box.Top, Is.EqualTo(1));
            Assert.That(stage.Board.WithKeys, Is.Null);
        }

        [Test]
        public void AClickOnTheSliderAloneDoesNotScroll()
        {
            // The slider stands at 71, 7 of 15 down its way. That share of two lines is less than one.
            TextBox box = stage.Box(7);
            box.Top = 1;
            stage.Down(ON_BAR, 75f);
            stage.Frame();
            Assert.That(box.Top, Is.EqualTo(1));
        }

        [Test]
        public void TheSliderFollowsThePointerFromWhereItWasTaken()
        {
            // 30 lines beyond the five, over a way of 15: two for each pixel.
            TextBox box = stage.Box(35);
            stage.Down(ON_BAR, 70f);
            Assert.That(box.Top, Is.Zero);
            Assert.That(Places(stage.Point(ON_BAR, 75f), "sliderb.tga"), Is.EqualTo("164 69 180 85"));
            Assert.That(box.Top, Is.EqualTo(10));

            // At its end it stays.
            Assert.That(Places(stage.Point(ON_BAR, 100f), "sliderb.tga"), Is.EqualTo("164 79 180 95"));
            Assert.That(box.Top, Is.EqualTo(30));
        }

        [TestCase(163f, 72f)]
        [TestCase(179f, 72f)]
        public void ASliderThatThePointerLeavesStandsStill(float x, float y)
        {
            TextBox box = stage.Box(35);
            stage.Down(ON_BAR, 70f);
            stage.Point(ON_BAR, 75f);
            stage.Point(x, y);
            Assert.That(box.Top, Is.EqualTo(4));
            Assert.That(Places(stage.Point(x, 80f), "sliderb.tga"), Is.EqualTo("164 66 180 82"));
            Assert.That(box.Top, Is.EqualTo(4));

            // It is taken anew where the pointer comes on it.
            stage.Point(ON_BAR, 80f);
            Assert.That(box.Top, Is.EqualTo(4));
            stage.Point(ON_BAR, 82f);
            Assert.That(box.Top, Is.EqualTo(8));
        }

        [TestCase(170f, 69)]
        [TestCase(163f, 71)]
        public void AKeyLeavesASliderWhereThePointerHasIt(float x, int slider)
        {
            // Beside the bar the pointer has lost it, and it goes with the lines.
            TextBox box = stage.Box(35);
            stage.Down(ON_BAR, 70f);
            stage.Point(x, 75f);
            stage.Board.Press("PGDN");
            Assert.That(box.Top, Is.EqualTo(14));
            Assert.That(Places(stage.Paint(), "sliderb.tga"), Is.EqualTo($"164 {slider} 180 {slider + 16}"));
        }

        [Test]
        public void ASliderThatThePointerHasPassedIsTakenAnew()
        {
            TextBox box = stage.Box(35);
            stage.Down(ON_BAR, 65f);
            stage.Point(ON_BAR, 105f);
            Assert.That(box.Top, Is.EqualTo(30));
            stage.Point(ON_BAR, 93f);
            Assert.That(box.Top, Is.EqualTo(30));
            stage.Point(ON_BAR, 89f);
            Assert.That(box.Top, Is.EqualTo(22));
        }

        [Test]
        public void ASliderThatIsLetGoStandsAtItsLines()
        {
            // Two lines beyond the five, and 12 of the 15 pixels: 1.6 lines, of which one is whole.
            TextBox box = stage.Box(7);
            stage.Down(ON_BAR, 70f);
            Assert.That(Places(stage.Point(ON_BAR, 82f), "sliderb.tga"), Is.EqualTo("164 76 180 92"));
            Assert.That(box.Top, Is.EqualTo(1));
            stage.Up();
            stage.Point(300f, 300f);
            Assert.That(box.Top, Is.EqualTo(1));
            Assert.That(Places(stage.Frame(), "slider.tga"), Is.EqualTo("164 71 180 87"));
        }

        [TestCase(143f, 75f)]
        [TestCase(201f, 75f)]
        [TestCase(170f, 29f)]
        [TestCase(170f, 131f)]
        public void FarFromTheBarTheLinesGoBackToWhereTheyWere(float x, float y)
        {
            TextBox box = stage.Box(35);
            box.Top = 4;
            stage.Down(ON_BAR, 70f);
            stage.Point(ON_BAR, 75f);
            Assert.That(box.Top, Is.EqualTo(14));
            stage.Point(x, y);
            Assert.That(box.Top, Is.EqualTo(4));
            stage.Point(ON_BAR, 75f);
            Assert.That(box.Top, Is.EqualTo(4));
            stage.Point(ON_BAR, 80f);
            Assert.That(box.Top, Is.EqualTo(14));
        }

        [Test]
        public void TheyGoBackAlsoWhenTheSliderWasLostBefore()
        {
            TextBox box = stage.Box(35);
            box.Top = 4;
            stage.Down(ON_BAR, 70f);
            stage.Point(150f, 75f);
            Assert.That(box.Top, Is.EqualTo(14));
            stage.Point(143f, 75f);
            Assert.That(box.Top, Is.EqualTo(4));
        }

        [TestCase(144f, 75f, 14)]
        [TestCase(200f, 75f, 14)]
        [TestCase(170f, 30f, 0)]
        [TestCase(170f, 130f, 30)]
        public void NearTheBarTheyDoNot(float x, float y, int then)
        {
            TextBox box = stage.Box(35);
            box.Top = 4;
            stage.Down(ON_BAR, 70f);
            stage.Point(x, y);
            Assert.That(box.Top, Is.EqualTo(then));
        }

        [TestCase("UPARROW", 9)]
        [TestCase("MWHEELUP", 9)]
        [TestCase("DOWNARROW", 11)]
        [TestCase("MWHEELDOWN", 11)]
        [TestCase("PGUP", 6)]
        [TestCase("PGDN", 14)]
        [TestCase("KP_PGUP", 6)]
        [TestCase("KP_PGDN", 14)]
        [TestCase("HOME", 0)]
        [TestCase("END", 15)]
        [TestCase("ENTER", 10)]
        public void KeysScroll(string key, int then)
        {
            TextBox box = stage.Box(20);
            box.Top = 10;
            stage.Board.WithKeys = box;
            Assert.That(stage.Board.Press(key), Is.True);
            Assert.That(box.Top, Is.EqualTo(then));
        }

        [Test]
        public void KeysDoNotScrollBeyondTheEnds()
        {
            TextBox box = stage.Box(7);
            stage.Board.WithKeys = box;
            stage.Board.Press("PGDN");
            Assert.That(box.Top, Is.EqualTo(2));
            stage.Board.Press("PGUP");
            Assert.That(box.Top, Is.Zero);
            box.Lines.RemoveRange(3, 4);
            stage.Board.Press("DOWNARROW");
            stage.Board.Press("END");
            Assert.That(box.Top, Is.Zero);
        }

        // The slider and the arrows.
        private static string Names(Painted painted) => string.Join(
            " ", painted.Things.Where(one => !one.StartsWith("box")).Select(one => one.Substring(0, one.IndexOf('.'))));

        private static string Places(Painted painted, string name) => Painted.Place(painted.Of(name));
    }
}
