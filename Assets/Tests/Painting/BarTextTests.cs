using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>What is written on a bar of figures and beside it. It stands at 200, 100.</summary>
    public sealed class BarTextTests
    {
        private static readonly string[] GRADES = { "one", "two", "three", "four", "five", "six" };

        private PanelStage stage;

        [SetUp]
        public void SetUp() => stage = new PanelStage();

        // Three letters of 6 are 18, and the font is 9 high. Of the small font five are 20, and it is 6 high.
        [TestCase("Abc", null, false, "176,99 Abc")]
        [TestCase("Abc", null, true, "236,90 Abc")]
        [TestCase("Abcde", "_anox6", true, "235,93 Abcde")]
        [TestCase("Abc", "_anoxthin", true, "238,90 Abc")]
        [TestCase("Abcde", "_anox6", false, "174,99 Abcde")]
        [TestCase("Ab", "nowhere", false, null)]
        [TestCase(null, null, false, null)]
        public void ATitleEndsBesideItOrStandsOverItsMiddle(string title, string font, bool isAbove, string expected)
        {
            FigureBar bar = PanelStage.Bar(50f);
            (bar.Title, bar.IsTitleAbove, bar.TitleFont) = (title, isAbove, font ?? bar.TitleFont);
            Assert.That(stage.Paint(bar).Rows, Is.EqualTo(expected == null ? new string[0] : new[] { expected }));
        }

        [Test]
        public void ATitleHasItsColourAndLiesOverTheBar()
        {
            FigureBar bar = PanelStage.Bar(50f);
            (bar.Title, bar.TitleColor, bar.Figures) = ("A", new Vector4(1f, 0f, 0f, 1f), BarFigures.Both);
            Painted painted = stage.Paint(bar);
            Assert.That(PanelStage.TextColor(painted, 'A'), Is.EqualTo("255 0 0 255"));
            Assert.That(painted.Order, Is.EqualTo("box text"));
            Assert.That(painted.Rows, Is.EqualTo(new[] { "188,99 A50/100" }));
        }

        [TestCase(30.9f, 45.5f, BarFigures.Both, "296,99 30/45")]
        [TestCase(30.9f, 45.5f, BarFigures.Missing, "296,99 14")]
        [TestCase(45f, 45f, BarFigures.Missing, "296,99 0")]
        [TestCase(-3.5f, 45f, BarFigures.Both, "296,99 -3/45")]
        [TestCase(7f, 0f, BarFigures.Both, "296,99 7/0")]
        [TestCase(7f, 9f, BarFigures.None, null)]
        public void FiguresAreWhole(float value, float most, BarFigures figures, string expected)
        {
            FigureBar bar = PanelStage.Bar(value);
            (bar.Most, bar.Figures) = (most, figures);
            Painted painted = stage.Paint(bar);
            Assert.That(painted.Rows, Is.EqualTo(expected == null ? new string[0] : new[] { expected }));
            if (expected != null)
            {
                Assert.That(Painted.ColorOf(painted.Cutouts.Last().First), Is.EqualTo("0 240 255 255"));
            }
        }

        [Test]
        public void AWordStandsInPlaceOfFigures()
        {
            FigureBar bar = PanelStage.Bar(50f);
            (bar.Word, bar.Figures) = ("much", BarFigures.Both);
            Assert.That(stage.Paint(bar).Rows, Is.EqualTo(new[] { "296,99 much" }));
            bar.Figures = BarFigures.None;
            Assert.That(stage.Paint(bar).Rows, Is.Empty);
        }

        [TestCase(15f, 100f, BarColors.ByValue, "one")]
        [TestCase(31f, 100f, BarColors.ByValue, "three")]
        [TestCase(76f, 100f, BarColors.ByValue, "six")]
        [TestCase(76f, 100f, BarColors.ByShare, "much")]
        [TestCase(76f, 0f, BarColors.ByValue, "much")]
        public void AGradeStandsInPlaceOfTheWord(float value, float most, BarColors colors, string expected)
        {
            FigureBar bar = PanelStage.Bar(value);
            (bar.Most, bar.Colors, bar.Word, bar.Grades) = (most, colors, "much", GRADES);
            bar.Figures = BarFigures.Both;
            Assert.That(stage.Paint(bar).Rows, Is.EqualTo(new[] { "296,99 " + expected }));
        }

        [TestCase(20f, 21f, "down", 1)]
        [TestCase(20f, 49.9f, "down", 1)]
        [TestCase(50f, 20f, "up", 2)]
        [TestCase(100f, 25f, "up", 5)]
        [TestCase(100f, 0f, "up", 5)]
        public void ArrowsShowHowMuchItHasChanged(float value, float before, string arrow, int count)
        {
            FigureBar bar = PanelStage.Bar(value);
            (bar.Before, bar.HasArrows, bar.Word, bar.Figures) = (before, true, "much", BarFigures.Both);
            Painted painted = stage.Paint(bar);
            Assert.That(painted.Rows, Is.Empty);
            Assert.That(painted.Pictures, Is.EqualTo(Enumerable.Range(0, count).Select(at =>
                $"fs_stat_{arrow}.tga {296 + 11 * at} 101 {306 + 11 * at} 112: 255 255 255 255")));
        }

        [Test]
        public void WhileItGrowsArrowsGoByWhatIsShown()
        {
            // Half of the second has gone by, and a quarter of 100 is shown.
            FigureBar bar = PanelStage.Bar(80f);
            (bar.Grown, bar.HasArrows, bar.Figures) = (0.5f, true, BarFigures.Both);
            Assert.That(stage.Paint(bar).Pictures.Select(one => one.Split(' ')[0]), Is.EqualTo(new[]
            {
                "fs_stat_down.tga", "fs_stat_down.tga", "fs_stat_down.tga",
            }));
            bar.Before = 25f;
            Assert.That(stage.Paint(bar).Rows, Is.EqualTo(new[] { "296,99 25/100" }));
        }

        [Test]
        public void WithoutAChangeOrWithoutArrowsThereAreFigures()
        {
            FigureBar bar = PanelStage.Bar(50f);
            (bar.HasArrows, bar.Figures) = (true, BarFigures.Both);
            Assert.That(stage.Paint(bar).Rows, Is.EqualTo(new[] { "296,99 50/100" }));
            (bar.HasArrows, bar.Before) = (false, 90f);
            Assert.That(stage.Paint(bar).Rows, Is.EqualTo(new[] { "296,99 50/100" }));
            bar.Figures = BarFigures.Missing;
            Assert.That(stage.Paint(bar).Rows, Is.EqualTo(new[] { "296,99 50" }));
        }

        [Test]
        public void AnUnknownOneHasQuestionMarks()
        {
            FigureBar bar = PanelStage.Bar(50f);
            (bar.IsUnknown, bar.HasArrows, bar.Before, bar.Word) = (true, true, 20f, "much");
            (bar.Title, bar.TitleColor, bar.Figures) = ("Health", new Vector4(1f, 1f, 0f, 1f), BarFigures.Both);
            Painted painted = stage.Paint(bar);
            Assert.That(painted.Rows, Is.EqualTo(new[] { "176,99 ??????" }));
            Assert.That(painted.Pictures, Has.Length.EqualTo(1), "the noise and no arrows");
            Assert.That(painted.Lefts, Is.EqualTo(new[] { 176f, 182f, 188f, 296f, 301f, 306f }));
            Assert.That(PanelStage.TextColor(painted, '?'), Is.EqualTo("255 255 0 102"));
            Assert.That(Painted.ColorOf(painted.Cutouts.Last().First), Is.EqualTo("0 240 255 102"));
            bar.Title = null;
            Assert.That(stage.Paint(bar).Rows, Is.EqualTo(new[] { "296,99 ???" }));
            bar.Title = string.Empty;
            Assert.That(stage.Paint(bar).Rows, Is.EqualTo(new[] { "176,99 ??????" }), "an empty title is one");
        }

        // A letter goes 8 on. With 50 the bar is filled up to 45, so the rest has its middle at 67.5.
        [TestCase(50f, 100f, "259,102 50", "255 255 0 255")]
        [TestCase(64.9f, 100f, "266,102 64", "255 255 0 255")]
        [TestCase(65f, 100f, "221,102 65", "2.5 2.5 2.5 255")]
        [TestCase(100f, 100f, "233,102 100", "2.5 2.5 2.5 255")]
        [TestCase(0.4f, 100f, "241,102 0", "255 255 0 255")]
        [TestCase(0f, 100f, "237,102 --", "255 255 0 255")]
        [TestCase(-5f, 100f, "237,102 --", "255 255 0 255")]
        [TestCase(5f, 0f, "237,102 --", "255 255 0 255")]
        public void AFigureInItIsWhereThereIsRoom(float value, float most, string expected, string color)
        {
            FigureBar bar = PanelStage.Bar(value);
            (bar.Most, bar.Figures, bar.Word, bar.HasArrows) = (most, BarFigures.Inside, "much", true);
            bar.Before = 0f;
            Painted painted = stage.Paint(bar);
            Assert.That(painted.Rows, Is.EqualTo(new[] { expected }));
            Assert.That(Painted.ColorOf(painted.Cutouts.Last().First), Is.EqualTo(color));
        }

        [Test]
        public void AFigureInItIsPlacedByTwoWholeHalves()
        {
            // The bar is filled up to 72, and the figure is 7 wide.
            stage.Shelf.AddFont("prochars2", 6, 9);
            FigureBar bar = PanelStage.Bar(8f);
            (bar.Most, bar.Figures) = (10f, BarFigures.Inside);
            Assert.That(stage.Paint(bar).Rows, Is.EqualTo(new[] { "233,102 8" }));
        }

        [Test]
        public void AFigureInItHasTheColourOfTheBar()
        {
            FigureBar bar = PanelStage.Bar(20f);
            (bar.Colors, bar.Figures) = (BarColors.ByShare, BarFigures.Inside);
            Assert.That(PanelStage.TextColor(stage.Paint(bar), '2'), Is.EqualTo("255 0 0 255"));
        }
    }
}
