using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>
    /// How a text gets into a box, and how the box shows it. A letter of the font "plain" goes 6 on, and a blank counts
    /// 7 when a text is broken. A line has room for 30 less than the box is wide.
    /// </summary>
    public class TextBoxTests
    {
        private const int MARGIN = 30;

        private BoardStage stage;

        [SetUp]
        public void SetUp() => stage = new BoardStage();

        [TestCase("aa bb", 32, "aa bb")]
        [TestCase("aa bb", 31, "aa|bb")]
        [TestCase("aa\tbb", 32, "aa\tbb")]
        [TestCase("aa\tbb", 31, "aa|bb")]
        [TestCase("aa bb cc", 39, "aa bb|cc")]
        [TestCase("aa bb cc", 38, "aa|bb cc")]
        [TestCase("aa  bb", 27, "aa |bb")]
        [TestCase("aa  bb", 26, "aa| bb")]
        [TestCase("aa bb\r\nc", 40, "aa bb|c")]
        [TestCase("aa bb\r\nc", 39, "aa|bb|c")]
        [TestCase("aa bb\nc", 39, "aa bb|c")]
        public void ATextIsBrokenAtTheLastBlankThatFitsItself(string text, int room, string lines) =>
            Assert.That(Broken(text, room), Is.EqualTo(lines));

        [TestCase("a\nb\n\nc", "a|b||c")]
        [TestCase("a\r\nb\r\n", "a|b")]
        [TestCase("", null)]
        [TestCase("\n", "")]
        [TestCase("   ", "   ")]
        public void LineBreaksEndLines(string text, string lines) =>
            Assert.That(Broken(text, 100), Is.EqualTo(lines));

        [TestCase("abcde", 20, "||cde")]
        [TestCase("a bcde f", 20, "a|||de|f")]
        [TestCase("abcde\r\nf", 32, "||cde|f")]
        public void AWordThatIsTooWideLosesLettersToEmptyLines(string text, int room, string lines) =>
            Assert.That(Broken(text, room), Is.EqualTo(lines));

        [Test]
        public void ATextIsBrokenOnceByFontAndWidthOfThatMoment()
        {
            TextBox box = stage.Box(0);
            box.Width = 32 + MARGIN;
            stage.Board.Write(box, "aa bb");
            box.Font = Control.USUAL_FONT;
            stage.Board.Write(box, "aa bb");
            box.Width = 200;
            stage.Board.Write(box, "aa bb");
            Assert.That(box.Lines, Is.EqualTo(new[] { "aa bb", "aa", "bb", "aa bb" }));
        }

        [Test]
        public void LinesStandInTheMiddleOfTheirHeight()
        {
            Assert.That(stage.Box(3).Rows, Is.EqualTo(5));

            // The font is 9 high, so 1 is over each letter and 2 are under it.
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "102,51 0", "102,63 1", "102,75 2" }));
        }

        [Test]
        public void OnlyWholeLinesFromTheTopOnAreShown()
        {
            TextBox box = stage.Box(9);
            box.Height = 59;
            box.Top = 2;
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "102,51 2", "102,63 3", "102,75 4", "102,87 5" }));
        }

        [Test]
        public void ABoxWithAFrameIsAsHighAsItsLines()
        {
            TextBox box = stage.Box(1);
            box.HasFrame = true;
            box.Height = 71;
            Painted painted = stage.Frame();
            Assert.That(painted.Boxes, Is.EquivalentTo(new[]
            {
                "100 49 181 50: 107 165 107 255", "100 110 181 111: 107 165 107 255", "99 50 100 110: 107 165 107 255",
                "181 50 182 110: 107 165 107 255", "100 50 181 110: 0 48 63 191",
            }));
            Assert.That(painted.Order, Is.EqualTo("box text"));
        }

        [Test]
        public void ADimBoxLooksLikeAnyOther()
        {
            TextBox box = stage.Box(9);
            string Look() => string.Join("; ", stage.Frame().Cutouts
                .Select(one => $"{one.First.Place} {one.Fourth.Place} {one.First.Color}"));
            string usual = Look();
            box.IsDim = true;
            Assert.That(Look(), Is.EqualTo(usual));
        }

        [Test]
        public void ANewLineDoesNotScroll()
        {
            TextBox box = stage.Box(9);
            box.Top = 2;
            stage.Board.Write(box, "more");
            Assert.That(box.Top, Is.EqualTo(2));
        }

        // The lines with a "|" between them; null for none.
        private string Broken(string text, int room)
        {
            TextBox box = stage.Box(0);
            box.Width = room + MARGIN;
            stage.Board.Write(box, text);
            return box.Lines.Any() ? string.Join("|", box.Lines) : null;
        }
    }
}
