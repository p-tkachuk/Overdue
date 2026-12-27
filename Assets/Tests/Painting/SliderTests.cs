using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>
    /// How the player works a slider. It is at 100, 50 and 100 wide and 24 high, so its bar goes from 105 to 195 and from
    /// 56 to 68. Its number is 40 of 100 at first.
    /// </summary>
    public sealed class SliderTests
    {
        private BoardStage stage;
        private NumberSlider slider;

        [SetUp]
        public void SetUp()
        {
            stage = new BoardStage();
            slider = stage.Slider(40f);
        }

        [TestCase(105f, 60f, "changed 0")]
        [TestCase(150f, 60f, "changed 50")]
        [TestCase(150.9f, 60f, "changed 50")]
        [TestCase(168f, 60f, "changed 70")]
        [TestCase(195f, 60f, "changed 100")]
        [TestCase(200f, 60f, "changed 100")]
        [TestCase(100f, 60f, "changed 0")]
        [TestCase(150f, 56f, "changed 50")]
        [TestCase(150f, 68f, "changed 50")]
        [TestCase(150f, 55f, "")]
        [TestCase(150f, 69f, "")]
        [TestCase(141f, 60f, "")]
        public void AClickOnTheBarSetsTheNumber(float x, float y, string expected)
        {
            stage.Down(x, y);
            Assert.That(stage.Taken(), Is.EqualTo(expected));
            Assert.That(stage.Board.WithKeys, Is.EqualTo(slider));
            Assert.That(slider.Bar.Before, Is.EqualTo(slider.Bar.Value));
        }

        [TestCase(186f, "")]
        [TestCase(187f, "changed 0")]
        [TestCase(303f, "changed 100")]
        [TestCase(304f, "")]
        public void ThirteenBesideTheBarStillCount(float x, string expected)
        {
            // The bar goes from 200 to 290.
            slider.Width = 290;
            stage.Down(x, 60f);
            Assert.That(stage.Taken(), Is.EqualTo(expected));
        }

        [TestCase(7f, 63, 4)]
        [TestCase(1f, 89, 0)]
        [TestCase(1f, 90, 1)]
        [TestCase(255f, 45, 127)]
        [TestCase(189f, 30, 63)]
        [TestCase(26f, 45, 13)]
        public void TheNumberIsWhole(float most, int pixels, int expected)
        {
            slider.Bar.Most = most;
            stage.Down(105f + pixels, 60f);
            Assert.That(slider.Bar.Value, Is.EqualTo((float)expected));
        }

        [Test]
        public void EveryTenthCanBePointedAt()
        {
            for (int tenth = 0; tenth <= 10; tenth++)
            {
                stage.Click(105f + 9 * tenth, 60f);
                Assert.That(slider.Bar.Value, Is.EqualTo(10f * tenth));
            }
        }

        [Test]
        public void ItFollowsThePointerUntilTheButtonGoesUp()
        {
            stage.Down(150f, 60f);
            stage.Taken();
            stage.Point(159f, 60f);
            stage.Point(159f, 61f);
            stage.Point(195f, 68f);
            Assert.That(stage.Taken(), Is.EqualTo("changed 60, changed 100"), "only when it is another");
            stage.Point(159f, 69f);
            stage.Point(300f, 60f);
            Assert.That(stage.Taken(), Is.Empty, "not on the bar");
            stage.Point(150f, 60f);
            stage.Pointer.Place = new System.Numerics.Vector2(105f, 60f);
            stage.Up();
            Assert.That(stage.Taken(), Is.EqualTo("changed 50, settled 50"));
            stage.Point(159f, 60f);
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void ItIsHeldBesideItselfToo()
        {
            // The control ends at 200, and the bar counts up to 208. There lies a button.
            stage.Button("other", 201, 50, 50, 24);
            stage.Down(150f, 60f);
            stage.Point(105f, 60f);
            stage.Taken();
            stage.Point(208f, 60f);
            Assert.That(stage.Taken(), Is.EqualTo("changed 100"));
            Assert.That(stage.Board.PointedAt, Is.InstanceOf<PushButton>());
            stage.Up();
            Assert.That(stage.Taken(), Is.EqualTo("settled 100, other released"));
        }

        [Test]
        public void AClickBesideTheBarHoldsNothing()
        {
            stage.Down(150f, 52f);
            stage.Point(150f, 60f);
            stage.Up();
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void ItSettlesOnceAlsoWithoutAnotherNumber()
        {
            stage.Click(141f, 60f);
            Assert.That(stage.Taken(), Is.EqualTo("settled 40"));
        }

        [Test]
        public void ItIsLetGoWithoutAWordWhenItIsNotThere()
        {
            stage.Down(150f, 60f);
            slider.IsHidden = true;
            stage.Frame();
            slider.IsHidden = false;
            stage.Point(159f, 60f);
            stage.Up();
            Assert.That(stage.Taken(), Is.EqualTo("changed 50"), "hidden");

            stage.Down(105f, 60f);
            stage.Board.Frame(false);
            stage.Point(159f, 60f);
            stage.Up();
            Assert.That(stage.Taken(), Is.EqualTo("changed 0"), "without the pointer");

            stage.Down(150f, 60f);
            stage.Board.Remove(slider);
            stage.Board.Add(slider);
            stage.Point(159f, 60f);
            stage.Up();
            Assert.That(stage.Taken(), Is.EqualTo("changed 50"), "taken away");
        }

        [Test]
        public void ADimOneIsStillHeld()
        {
            stage.Down(150f, 60f);
            slider.IsDim = true;
            stage.Point(159f, 60f);
            stage.Up();
            Assert.That(stage.Taken(), Is.EqualTo("changed 50, changed 60, settled 60"));
            stage.Down(150f, 60f);
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void WhatIsAskedCanTakeItAway()
        {
            slider.Changed = () => stage.Board.Clear();
            stage.Down(150f, 60f);
            stage.Point(159f, 60f);
            stage.Up();
            Assert.That(slider.Bar.Value, Is.EqualTo(50f));
            Assert.That(stage.Taken(), Is.Empty);

            stage.Board.Add(slider);
            stage.Board.WithKeys = slider;
            stage.Board.Press("+");
            Assert.That(slider.Bar.Value, Is.EqualTo(60f));
            Assert.That(stage.Taken(), Is.Empty, "it is not settled any more");
        }

        [Test]
        public void AFieldThatIsFinishedCanTakeItAwayBeforeItIsClicked()
        {
            EditField field = stage.Field("abc");
            field.Y = 200;
            stage.Board.WithKeys = field;
            field.Finished = () => stage.Board.Remove(slider);
            stage.Down(150f, 60f);
            Assert.That(slider.Bar.Value, Is.EqualTo(40f));
        }

        [TestCase("+", HeldKeys.None, 50)]
        [TestCase("=", HeldKeys.None, 50)]
        [TestCase("KP_PLUS", HeldKeys.None, 50)]
        [TestCase("RIGHTARROW", HeldKeys.Shift, 50)]
        [TestCase("RIGHTARROW", HeldKeys.Control, 41)]
        [TestCase("-", HeldKeys.None, 30)]
        [TestCase("KP_MINUS", HeldKeys.None, 30)]
        [TestCase("LEFTARROW", HeldKeys.None, 30)]
        [TestCase("LEFTARROW", HeldKeys.Control | HeldKeys.Shift, 39)]
        [TestCase("0", HeldKeys.Control, 100)]
        [TestCase("1", HeldKeys.Control, 10)]
        [TestCase("7", HeldKeys.Control, 70)]
        [TestCase("9", HeldKeys.Control, 90)]
        public void KeysSetTheNumber(string key, HeldKeys held, int expected)
        {
            stage.Board.WithKeys = slider;
            Assert.That(stage.Board.Press(key, held), Is.True);
            Assert.That(stage.Taken(), Is.EqualTo($"changed {expected}, settled {expected}"));
            Assert.That(slider.Bar.Before, Is.EqualTo((float)expected));
        }

        [TestCase(33f, "9", 29)]
        [TestCase(5f, "3", 1)]
        [TestCase(8f, "0", 8)]
        public void ADigitWithControlIsSoManyTenthsOfTheMost(float most, string key, int expected)
        {
            slider.Bar.Most = most;
            stage.Board.WithKeys = slider;
            stage.Board.Press(key, HeldKeys.Control);
            Assert.That(stage.Taken(), Is.EqualTo($"changed {expected}, settled {expected}"));
        }

        [TestCase("4", "UPARROW", "ENTER", "a", "KP_4")]
        public void OtherKeysDoNothing(params string[] keys)
        {
            stage.Board.WithKeys = slider;
            foreach (string key in keys)
            {
                Assert.That(stage.Board.Press(key), Is.True);
            }

            Assert.That(stage.Taken(), Is.Empty);
            stage.Board.Press("ESCAPE");
            Assert.That(stage.Board.WithKeys, Is.Null);
        }

        [TestCase(95f, 100f, "+", 100f)]
        [TestCase(100f, 100f, "+", 100f)]
        [TestCase(4f, 100f, "-", 0f)]
        [TestCase(20.7f, 100f, "+", 30f)]
        [TestCase(20.7f, 100f, "-", 10f)]
        [TestCase(3f, 9f, "+", 3f)]
        [TestCase(3f, 25f, "+", 5f)]
        public void StepsAreTenthsAndStayWithinTheBar(float value, float most, string key, float expected)
        {
            (slider.Bar.Value, slider.Bar.Most) = (value, most);
            stage.Board.WithKeys = slider;
            stage.Board.Press(key);
            Assert.That(slider.Bar.Value, Is.EqualTo(expected));
            string changed = value == expected ? string.Empty : $"changed {expected}, ";
            Assert.That(stage.Taken(), Is.EqualTo($"{changed}settled {expected}"));
        }

        [Test]
        public void ANumberThatIsOnlyCutIsAnotherToo()
        {
            (slider.Bar.Value, slider.Bar.Most) = (3.5f, 9f);
            stage.Board.WithKeys = slider;
            stage.Board.Press("+");
            Assert.That(stage.Taken(), Is.EqualTo("changed 3, settled 3"));
        }

        [TestCase(4f, 100f, "2", 42f)]
        [TestCase(0f, 100f, "7", 7f)]
        [TestCase(42f, 100f, "7", 27f)]
        [TestCase(10f, 100f, "0", 100f)]
        [TestCase(10f, 100f, "1", 1f)]
        [TestCase(100f, 100f, "5", 5f)]
        [TestCase(50f, 100f, "0", 0f)]
        [TestCase(3f, 5f, "8", 0f)]
        [TestCase(120f, 250f, "3", 203f)]
        [TestCase(12.9f, 250f, "3", 123f)]
        public void DigitsMakeANumber(float value, float most, string key, float expected)
        {
            (slider.Bar.Value, slider.Bar.Most, slider.TakesDigits) = (value, most, true);
            stage.Board.WithKeys = slider;
            stage.Board.Press(key);
            Assert.That(slider.Bar.Value, Is.EqualTo(expected));
        }

        [Test]
        public void WhoeverOwnsItCanSetItUnasked()
        {
            slider.Bar.Value = 77f;
            stage.Frame();
            Assert.That(stage.Taken(), Is.Empty);
            stage.Board.WithKeys = slider;
            stage.Board.Press("+", HeldKeys.Control);
            Assert.That(stage.Taken(), Is.EqualTo("changed 78, settled 78"));
        }

        [TestCase(100, 24, "105 56 195 68")]
        [TestCase(121, 31, "115 59 205 71")]
        [TestCase(61, 5, "86 47 176 59")]
        public void ItsBarIsInItsMiddle(int width, int height, string expected)
        {
            stage.Shelf.Add("graphics/interface/fatstat/fs_border.tga", 64, 64);
            stage.Shelf.Add("graphics/interface/fatstat/fs_borderhi.tga", 64, 64);
            (slider.Width, slider.Height, slider.Bar.Value, slider.Bar.Before) = (width, height, 0f, 0f);
            Painted painted = stage.Paint();
            Assert.That(painted.Order, Is.EqualTo("fs_border.tga box"));
            string[] whole = expected.Split(' ');
            string[] boxes = painted.Boxes;
            Assert.That(boxes.First(), Does.StartWith($"{whole[0]} {whole[1]} {whole[2]} "));
            Assert.That(boxes.Last(), Does.Contain($" {whole[2]} {whole[3]}: "));
            stage.Point(110f, 52f);
            Assert.That(stage.Paint().Order, Is.EqualTo("fs_border.tga box"), "pointing at it changes nothing");
            slider.IsDim = true;
            Assert.That(stage.Paint().Order, Is.EqualTo("fs_border.tga box"));
            stage.Board.WithKeys = slider;
            Assert.That(stage.Paint().Order, Is.EqualTo("fs_borderhi.tga box"));
            Assert.That(slider.Bar.IsLit, Is.True);
        }

        [Test]
        public void ItLooksLikeTheBarOfPanels()
        {
            (slider.Bar.Title, slider.Bar.Figures) = ("Volume", BarFigures.Both);
            PanelStage.AddFonts(stage.Shelf);
            var expected = new Painted(stage.Shelf);
            slider.Bar.IsLit = false;
            PaintingUnderTest.Panels(stage.Painter, stage.Clock).Bar(
                expected.Cutouts, new System.Numerics.Vector2(105f, 56f), slider.Bar);
            Painted painted = stage.Paint();
            Assert.That(painted.Boxes, Is.EqualTo(expected.Boxes));
            Assert.That(painted.Rows, Is.EqualTo(new[] { "138,49 Volume", "201,55 40/100" }));
            slider.IsUnseen = true;
            Assert.That(stage.Paint().Cutouts, Is.Empty);
        }
    }
}
