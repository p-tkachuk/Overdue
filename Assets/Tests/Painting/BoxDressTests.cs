using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>What boxes of text in menus have that those of dialogs do not.</summary>
    public sealed class BoxDressTests
    {
        private static readonly Vector4 CYAN = new Vector4(0f, 240f, 255f, 255f) / 255f;

        private BoardStage stage;

        [SetUp]
        public void SetUp() => stage = new BoardStage();

        [Test]
        public void ALineIsAsWideAsTheMarginLeaves()
        {
            // "aa bb" is 31 wide when it is broken.
            TextBox box = stage.Box(0);
            box.Width = 66;
            stage.Board.Write(box, "aa bb");
            box.Margin = 34;
            stage.Board.Write(box, "aa bb");
            box.Margin = 35;
            stage.Board.Write(box, "aa bb");
            Assert.That(box.Lines, Is.EqualTo(new[] { "aa bb", "aa bb", "aa", "bb" }));
        }

        [Test]
        public void LinesHaveTheColorOfTheBox()
        {
            TextBox box = stage.Box(1);
            box.Lines[0] = "a";
            box.TextColor = CYAN;
            stage.Board.WithKeys = box;
            Assert.That(Painted.ColorOf(stage.Point(110f, 60f).Letter('a').First), Is.EqualTo("0 240 255 255"));
        }

        // The letters go 6, the box is 80 wide, and its bar takes 16.
        [TestCase(5, 13)]
        [TestCase(6, 10)]
        public void LinesAreCutBeforeTheBar(int lines, int letters)
        {
            TextBox box = stage.Box(lines);
            box.Lines[0] = "abcdefghijklmnopqrstuvwxyz";
            Assert.That(stage.Frame().Rows[0], Is.EqualTo("102,51 " + box.Lines[0].Substring(0, letters)));
        }

        [TestCase(5, "102 66 178 68: 0 240 255 255")]
        [TestCase(6, "102 66 162 68: 0 240 255 255")]
        public void ALineCanBeARule(int lines, string rule)
        {
            TextBox box = stage.Box(lines);
            box.Lines[1] = "//- and more";
            box.TextColor = CYAN;
            Painted painted = stage.Frame();
            Assert.That(painted.Boxes, Has.Member(rule));
            Assert.That(painted.Rows.Take(2), Is.EqualTo(new[] { "102,51 0", "102,75 2" }));
        }

        [Test]
        public void ARuleGoesByTheHeightOfLines()
        {
            TextBox box = stage.Box(0);
            box.LineHeight = 15;
            box.Lines.AddRange(new[] { "a", " //-", "//-" });

            // Half of 15 is 7. The space before the second one makes it a text.
            Assert.That(stage.Frame().Boxes, Is.EqualTo(new[] { "102 85 178 87: 255 255 255 255" }));
        }

        [Test]
        public void ABarCanBeWithoutASlider()
        {
            TextBox box = stage.Box(20);
            box.HasSlider = false;
            Assert.That(Names(stage.Frame()), Is.EqualTo("upbtn downbtn"));
            Assert.That(Names(stage.Point(170f, 70f)), Is.EqualTo("upbtn downbtnb"));
            Assert.That(Names(stage.Point(170f, 63f)), Is.EqualTo("upbtnb downbtn"));
            stage.Down(170f, 64f);
            Assert.That(box.Top, Is.EqualTo(1));
            Assert.That(Names(stage.Point(170f, 80f)), Is.EqualTo("upbtn downbtnp"));
            Assert.That(box.Top, Is.EqualTo(1));
            stage.Up();
            stage.Click(170f, 52f);
            Assert.That(box.Top, Is.Zero);
            stage.Board.Press("PGDN");
            Assert.That(box.Top, Is.EqualTo(4));
        }

        [TestCase("| aa bb cc", 60, "| aa bb|  cc")]
        [TestCase("@ aa bb cc", 60, "@ aa bb|  cc")]
        [TestCase("aa | bb cc", 52, "aa | bb|     cc")]
        [TestCase("aa bb\naa | b\nc", 60, "aa bb|aa | b|     c")]
        [TestCase("| aa\nbb\n@ c\nd", 60, "| aa|  bb|@ c|  d")]
        [TestCase("| aa bb cc dd", 52, "| aa bb|  cc dd")]
        [TestCase("| aa bbb cc dd", 47, "| aa|  bbb|  cc dd")]
        [TestCase("| a\n\nb", 60, "| a|  |  b")]
        [TestCase("a|b c d e", 40, "a|b c|   d|   e")]
        [TestCase("aa bb", 32, "aa bb")]
        public void LinesHangUnderTheTextOfTheirBullet(string text, int room, string lines) =>
            Assert.That(Hanging(text, room), Is.EqualTo(lines));

        [Test]
        public void EachTextHangsByItself()
        {
            TextBox box = stage.Box(0);
            (box.Width, box.HasHangingLines) = (200, true);
            stage.Board.Write(box, "| a\nb");
            stage.Board.Write(box, "c");
            box.HasHangingLines = false;
            stage.Board.Write(box, "| a\nb");
            Assert.That(box.Lines, Is.EqualTo(new[] { "| a", "  b", "c", "| a", "b" }));
        }

        [Test]
        public void BreakingEndsWhateverTheWordsAre()
        {
            // The word has room, but not behind two spaces.
            string lines = Hanging("| a\nbbbbb c", 40).Replace(" ", string.Empty);
            Assert.That(lines.Replace("|", string.Empty), Does.StartWith("a").And.EndsWith("c"));
        }

        private string Hanging(string text, int room)
        {
            TextBox box = stage.Box(0);
            (box.Width, box.HasHangingLines) = (room + box.Margin, true);
            stage.Board.Write(box, text);
            return string.Join("|", box.Lines);
        }

        private static string Names(Painted painted) => string.Join(
            " ", painted.Things.Where(one => !one.StartsWith("box")).Select(one => one.Substring(0, one.IndexOf('.'))));
    }
}
