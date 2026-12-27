using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>Frames with titles, columns with their names, and the line of help.</summary>
    public sealed class PanelTests
    {
        private static readonly Vector2 FROM = new Vector2(100f, 50f);
        private static readonly Vector2 SIZE = new Vector2(33f, 40f);

        private PanelStage stage;

        [SetUp]
        public void SetUp() => stage = new PanelStage();

        [TestCase(null, false, "fs_border.tga")]
        [TestCase(null, true, "fs_borderhi.tga")]
        [TestCase("", false, "fs_borderthk.tga")]
        [TestCase("", true, "fs_borderthkhi.tga")]
        public void AFrameWithATitleIsThicker(string title, bool isLit, string frame)
        {
            Painted painted = stage.New();
            stage.Panels.Panel(painted.Cutouts, FROM, SIZE, title, isLit);
            Assert.That(painted.Order, Is.EqualTo(frame));
            Assert.That(painted.Things[0], Is.EqualTo(frame + " 84 34 100 50"));
            Assert.That(painted.Things[2], Is.EqualTo(frame + " 133 90 149 106"));
        }

        // The font is 9 high, so half of it is 4. Three letters are 18, and the middle is at 116.
        [TestCase(false, "102,38 Abc")]
        [TestCase(true, "107,38 Abc")]
        public void ATitleStandsAboveTheFrame(bool isCentered, string expected)
        {
            Painted painted = stage.New();
            stage.Panels.Panel(painted.Cutouts, FROM, SIZE, "Abc", false, isCentered);
            Assert.That(painted.Rows, Is.EqualTo(new[] { expected }));
            Assert.That(painted.Order, Is.EqualTo("fs_borderthk.tga text"));
            Assert.That(PanelStage.TextColor(painted, 'A'), Is.EqualTo("255 255 255 255"));
        }

        [TestCase(0, false, false, "fs_border.tga proc_group1.atd")]
        [TestCase(1, false, false, "fs_border.tga proc_group2.atd")]
        [TestCase(2, true, false, "fs_borderhi.tga proc_group3.atd")]
        [TestCase(2, false, true, "fs_border.tga fs_procgroup_still.tga")]
        [TestCase(2, true, true, "fs_borderhi.tga proc_group3.atd")]
        public void AColumnHasAMovingPicture(int picture, bool isChosen, bool isDim, string expected)
        {
            PanelColumn column = Column();
            (column.Picture, column.IsChosen, column.IsDim) = (picture, isChosen, isDim);
            Painted painted = stage.New();
            stage.Panels.Column(painted.Cutouts, column, true);
            Assert.That(painted.Order, Is.EqualTo(expected));
            Assert.That(painted.Pictures.Last(), Does.EndWith(" 100 50 201 351: 255 255 255 255"));
            painted = stage.New();
            stage.Panels.Column(painted.Cutouts, column, false);
            Assert.That(painted.Order, Is.EqualTo(expected.Split(' ')[0]));
        }

        [Test]
        public void TheNameOfAChosenColumnIsAtItsTop()
        {
            // Eight letters and a space of 8 are 48 wide, and the middle of the column is at 150.
            PanelColumn column = Column();
            (column.IsChosen, column.IsDim) = (true, true);
            Painted painted = Name(column);
            Assert.That(painted.Pictures, Is.EqualTo(new[] { "fs_alphasquare.tga 100 51 201 75: 255 255 255 204" }));
            Assert.That(painted.Rows, Is.EqualTo(new[] { "126,55 Somewhat" }));
            Assert.That(painted.Lefts[4] - painted.Lefts[3], Is.EqualTo(5f + stage.Painter.Font("_anoxthin").Width(" ")));
            Assert.That(PanelStage.TextColor(painted, 'S'), Is.EqualTo("0 240 255 255"));
            Assert.That(painted.Order, Is.EqualTo("fs_alphasquare.tga text"));
        }

        [Test]
        public void TheNameOfAChosenColumnIsPlacedByTwoWholeHalves()
        {
            PanelColumn column = Column();
            (column.Size, column.Name, column.IsChosen) = (new Vector2(200f, 351f), "Abc", true);
            Assert.That(Name(column).Rows, Is.EqualTo(new[] { "193,55 Abc" }));
        }

        [Test]
        public void TwoLinesOfANameAreOneWithASpaceBetweenWhenItIsChosen()
        {
            stage.Shelf.AddFont("_anoxthin", letter => (letter == '\n' ? 1 : 4, 9));
            PanelColumn column = Column();
            column.IsChosen = true;
            float[] broken = Name(column).Lefts;
            column.Name = "Some what";
            Assert.That(broken, Is.EqualTo(Name(column).Lefts));
        }

        [Test]
        public void TheNamesOfOthersAreInTheirMiddle()
        {
            // Two lines of 9 in 301 begin 141 below 50. Each has four letters of 7.
            Painted painted = Name(Column());
            Assert.That(painted.Pictures, Is.EqualTo(new[] { "fs_alphasquare.tga 100 168 201 232: 255 255 255 229.5" }));
            Assert.That(painted.Rows, Is.EqualTo(new[] { "136,191 Some", "136,200 what" }));
        }

        [TestCase(0f, "63.8")]
        [TestCase(0.75f, "159.4")]
        [TestCase(1.5f, "255")]
        [TestCase(2.25f, "159.4")]
        [TestCase(3f, "63.8")]
        [TestCase(3.75f, "159.4")]
        public void TheirNamesComeAndGo(float seconds, string alpha)
        {
            // The game's time stands still in menus.
            for (int step = 0; step < 4; step++)
            {
                stage.Clock.Advance(seconds / 4f, true, true);
            }

            Assert.That(PanelStage.TextColor(Name(Column()), 'S'), Is.EqualTo("0 240 255 " + alpha));
            PanelColumn dim = Column();
            dim.IsDim = true;
            Assert.That(PanelStage.TextColor(Name(dim), 'S'), Is.EqualTo("0 240 255 64"));
        }

        [Test]
        public void AColumnCanBeWithoutAName()
        {
            PanelColumn column = Column();
            column.Name = null;
            Assert.That(Name(column).Order, Is.EqualTo("fs_alphasquare.tga"));
            column.IsChosen = true;
            Assert.That(Name(column).Order, Is.EqualTo("fs_alphasquare.tga"));
        }

        [Test]
        public void TheLineOfHelpIsMadeOfSquares()
        {
            Painted painted = Help("_anoxthin", null);
            Assert.That(painted.Cutouts, Has.Count.EqualTo(34));
            Assert.That(painted.Things[0], Is.EqualTo("borders.bmp 0 460 19 479"));
            Assert.That(painted.Things[1], Is.EqualTo("borders.bmp 19 460 38 479"));
            Assert.That(painted.Things[32], Is.EqualTo("borders.bmp 608 460 627 479"));
            Assert.That(painted.Things[33], Is.EqualTo("borders.bmp 621 460 640 479"));
            Assert.That(new[] { 0, 1, 32, 33 }.Select(at => Painted.Part(painted.Cutouts[at])), Is.EqualTo(new[]
            {
                "19 19 38 38", "19 38 38 57", "19 38 38 57", "19 0 38 19",
            }));
        }

        [TestCase("_anoxthin", "Abc", "6,466 Abc")]
        [TestCase("_anox6", "Abc", "6,467 Abc")]
        [TestCase("_anox6", "", null)]
        [TestCase("nowhere", "Abc", null)]
        public void ItsTextIsInItsMiddle(string font, string text, string expected)
        {
            Painted painted = Help(font, text);
            Assert.That(painted.Rows, Is.EqualTo(expected == null ? new string[0] : new[] { expected }));
            Assert.That(painted.Things, Has.Length.EqualTo(34));
            if (expected != null)
            {
                Assert.That(PanelStage.TextColor(painted, 'A'), Is.EqualTo("255 255 0 255"));
                Assert.That(painted.Order, Is.EqualTo("borders.bmp text"));
            }
        }

        [Test]
        public void APartOfAPictureCanHaveAColour()
        {
            Painted painted = stage.New();
            bool isThere = stage.Painter.Part(
                painted.Cutouts, "graphics/interface/fatstat/borders.bmp", FROM, new Vector2(3f, 4f),
                new Vector2(10f, 20f), new Vector4(1f, 0.2f, 0f, 0.6f));
            Assert.That(isThere, Is.True);
            Assert.That(painted.Pictures, Is.EqualTo(new[] { "borders.bmp 100 50 110 70: 255 51 0 153" }));
            Assert.That(Painted.Part(painted.Cutouts[0]), Is.EqualTo("3 4 13 24"));
        }

        // 32 has room for four letters of 6, and not with a space of 8 among them.
        [TestCase("ab\ncd", 90, "ab|cd")]
        [TestCase("ab cd\nef gh", 90, "abcd|efgh")]
        [TestCase("ab cd\nef", 32, "ab|cd|ef")]
        [TestCase("abcd\nef", 32, "abcd|ef")]
        [TestCase("ab\n", 90, "ab")]
        public void ATextInTheMiddleBreaksAtALineFeed(string text, int width, string expected)
        {
            Painted painted = stage.New();
            stage.Painter.Font("_anox10").Middle(painted.Cutouts, text, 0, 0, width, 100, Vector4.One);
            Assert.That(painted.Rows.Select(row => row.Split(' ')[1]), Is.EqualTo(expected.Split('|')));
        }

        // From 100 to 201 and from 50 to 351.
        private static PanelColumn Column() =>
            new PanelColumn { From = FROM, Size = new Vector2(101f, 301f), Name = "Some\nwhat" };

        private Painted Name(PanelColumn column)
        {
            Painted painted = stage.New();
            stage.Panels.ColumnName(painted.Cutouts, column);
            return painted;
        }

        private Painted Help(string font, string text)
        {
            Painted painted = stage.New();
            stage.Panels.HelpLine(painted.Cutouts, font, text, new Vector4(1f, 1f, 0f, 1f));
            return painted;
        }
    }
}
