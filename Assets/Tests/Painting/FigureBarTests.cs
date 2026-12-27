using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>What a bar of figures is filled with. It stands at 200, 100.</summary>
    public sealed class FigureBarTests
    {
        private PanelStage stage;

        [SetUp]
        public void SetUp() => stage = new PanelStage();

        [Test]
        public void ItIsShadedInThreeBands()
        {
            FigureBar bar = PanelStage.Bar(50f);
            Assert.That(PanelStage.Shades(stage.Paint(bar)), Is.EqualTo(new[]
            {
                "0-45 0-4: 52 48 0 > 255 255 0", "0-45 4-9: 255 255 0 > 176 160 0", "0-45 9-12: 176 160 0 > 52 48 0",
            }));
        }

        [TestCase(false, "fs_border.tga")]
        [TestCase(true, "fs_borderhi.tga")]
        public void AFrameHasAnEmptyBarInIt(bool isLit, string frame)
        {
            FigureBar bar = PanelStage.Bar(0f);
            (bar.HasFrame, bar.IsLit) = (true, isLit);
            Painted painted = stage.Paint(bar);
            Assert.That(painted.Order, Is.EqualTo(frame + " box"));
            Assert.That(painted.Things[0], Is.EqualTo(frame + " 184 84 200 100"));
            Assert.That(PanelStage.Shades(painted), Is.EqualTo(new[]
            {
                "0-90 0-4: 5 5 5 > 16 16 16", "0-90 4-9: 16 16 16 > 32 32 32", "0-90 9-12: 32 32 32 > 5 5 5",
            }));
        }

        [TestCase(0f, 100f, null)]
        [TestCase(-20f, 100f, null)]
        [TestCase(0.55f, 100f, null)]
        [TestCase(0.56f, 100f, "0-1")]
        [TestCase(1.6f, 100f, "0-1")]
        [TestCase(1.7f, 100f, "0-2")]
        [TestCase(99f, 100f, "0-89")]
        [TestCase(99.5f, 100f, "0-90")]
        [TestCase(700f, 100f, "0-90")]
        [TestCase(1f, 3f, "0-30")]
        [TestCase(5f, 0f, null)]
        [TestCase(5f, -1f, null)]
        public void ItsLengthIsRounded(float value, float most, string filled)
        {
            FigureBar bar = PanelStage.Bar(value);
            bar.Most = most;
            string[] expected = filled == null ? new string[0] : new[] { filled + ": 52 48 0" };
            Assert.That(PanelStage.Tops(stage.Paint(bar)), Is.EqualTo(expected));
        }

        [Test]
        public void WhatIsLostIsGrey()
        {
            FigureBar bar = PanelStage.Bar(20f);
            bar.Before = 50f;
            string[] shades = PanelStage.Shades(stage.Paint(bar));
            Assert.That(shades.Take(3), Has.All.StartsWith("0-18 "));
            Assert.That(shades.Skip(3), Is.EqualTo(new[]
            {
                "18-45 0-4: 32 32 32 > 128 128 128", "18-45 4-9: 128 128 128 > 64 64 64",
                "18-45 9-12: 64 64 64 > 32 32 32",
            }));
            bar.Value = 60f;
            Assert.That(PanelStage.Tops(stage.Paint(bar)), Is.EqualTo(new[] { "0-54: 52 48 0" }), "what is won is not");
        }

        [TestCase(20f, 50f, "18-45")]
        [TestCase(50f, 20f, null)]
        [TestCase(60f, 170f, "54-90")]
        [TestCase(-10f, 20f, "0-27")]
        public void ItCanBeFilledFromWhatWasBefore(float before, float value, string filled)
        {
            FigureBar bar = PanelStage.Bar(value);
            (bar.Before, bar.IsFromBefore) = (before, true);
            string[] expected = filled == null ? new string[0] : new[] { filled + ": 52 48 0" };
            Assert.That(PanelStage.Tops(stage.Paint(bar)), Is.EqualTo(expected));
        }

        [Test]
        public void LinesRunThroughAllThatIsFilled()
        {
            FigureBar bar = PanelStage.Bar(20f);
            (bar.Before, bar.HasLines, bar.HasFrame) = (50f, true, true);
            string[] lines = PanelStage.Shades(stage.Paint(bar)).Where(one => one.Contains(": 0 ")).ToArray();
            Assert.That(lines.Take(5), Is.EqualTo(new[]
            {
                "0-18 2-3: 0 32 0 > 0 32 0", "0-18 4-5: 0 48 0 > 0 48 0", "0-18 6-7: 0 96 0 > 0 96 0",
                "0-18 8-9: 0 48 0 > 0 48 0", "0-18 10-11: 0 32 0 > 0 32 0",
            }));
            Assert.That(lines.Skip(5).Select(one => one.Split(' ')[0]), Is.EqualTo(Enumerable.Repeat("18-45", 5)));
        }

        [TestCase(24f, "48 0 0 > 255 0 0", "160 0 0 > 48 0 0")]
        [TestCase(25f, "0 32 0 > 0 160 0", "0 64 0 > 0 32 0")]
        [TestCase(74f, "0 32 0 > 0 160 0", "0 64 0 > 0 32 0")]
        [TestCase(75f, "0 48 0 > 0 255 0", "0 160 0 > 0 48 0")]
        [TestCase(150f, "0 48 0 > 0 255 0", "0 160 0 > 0 48 0")]
        public void ItCanBeColouredByItsShare(float value, string upper, string lower)
        {
            FigureBar bar = PanelStage.Bar(value * 2f);
            (bar.Colors, bar.Most) = (BarColors.ByShare, 200f);
            AssertColours(bar, upper, lower);
        }

        [TestCase(15f, "48 0 0 > 255 0 0", "160 0 0 > 48 0 0")]
        [TestCase(15.5f, "48 25 0 > 255 128 0", "160 80 0 > 48 25 0")]
        [TestCase(30f, "48 25 0 > 255 128 0", "160 80 0 > 48 25 0")]
        [TestCase(45f, "52 48 0 > 255 255 0", "176 160 0 > 52 48 0")]
        [TestCase(60f, "0 32 0 > 0 160 0", "0 64 0 > 0 32 0")]
        [TestCase(75f, "0 48 0 > 0 255 0", "0 160 0 > 0 48 0")]
        [TestCase(76f, "0 128 0 > 0 255 0", "0 192 0 > 0 128 0")]
        public void ItCanBeColouredByItsValue(float value, string upper, string lower)
        {
            // Whatever the most is.
            FigureBar bar = PanelStage.Bar(value);
            (bar.Colors, bar.Most) = (BarColors.ByValue, 80f);
            AssertColours(bar, upper, lower);
        }

        [TestCase(50f, 50f, 80f, "72-73: 48 48 48")]
        [TestCase(50f, 50f, 50f, "45-46: 1 1 1")]
        [TestCase(50f, 20f, 50f, "45-46: 1 1 1")]
        [TestCase(20f, 80f, 60f, "54-55: 1 1 1")]
        [TestCase(20f, 80f, 81f, "73-74: 48 48 48")]
        [TestCase(100f, 100f, 100f, "89-90: 1 1 1")]
        [TestCase(20f, 20f, 300f, "89-90: 48 48 48")]
        [TestCase(20f, 20f, 0.3f, null)]
        [TestCase(20f, 20f, 0f, null)]
        public void AMarkIsDarkWithinWhatIsOrWas(float value, float before, float mark, string expected)
        {
            FigureBar bar = PanelStage.Bar(value);
            (bar.Before, bar.Mark) = (before, mark);
            string[] marks = PanelStage.Tops(stage.Paint(bar)).Where(one => !one.StartsWith("0-") && !one.Contains("32"))
                .ToArray();
            Assert.That(marks, Is.EqualTo(expected == null ? new string[0] : new[] { expected }));
        }

        [Test]
        public void WhatIsNotFilledHasABrightMarkAlone()
        {
            FigureBar bar = PanelStage.Bar(50f);
            (bar.Mark, bar.IsFilled, bar.HasLines) = (10f, false, true);
            Assert.That(PanelStage.Shades(stage.Paint(bar)), Is.EqualTo(new[]
            {
                "9-10 0-4: 48 48 48 > 255 255 255", "9-10 4-9: 255 255 255 > 160 160 160",
                "9-10 9-12: 160 160 160 > 48 48 48",
            }));
        }

        [Test]
        public void AnUnknownOneIsNoise()
        {
            FigureBar bar = PanelStage.Bar(50f);
            (bar.IsUnknown, bar.Mark, bar.HasFrame) = (true, 20f, true);
            Painted painted = stage.Paint(bar);
            Assert.That(PanelStage.Tops(painted), Is.EqualTo(new[] { "0-90: 5 5 5" }));
            Assert.That(painted.Pictures.Last(), Is.EqualTo("proc_whitenoise.atd 200 100 290 112: 255 255 255 51"));
            (bar.IsFilled, bar.HasFrame) = (false, false);
            painted = stage.Paint(bar);
            Assert.That(PanelStage.Tops(painted), Is.Empty);
            Assert.That(painted.Pictures, Has.Length.EqualTo(1), "noise also where nothing is filled");
        }

        // Its share is taken twice, of the most.
        [TestCase(0f, 100f, null)]
        [TestCase(0.5f, 100f, "0-23")]
        [TestCase(0.5f, 20f, "0-18")]
        [TestCase(0.9f, 100f, "0-73")]
        [TestCase(1f, 100f, "0-90")]
        public void ItGrowsSlowlyAtFirst(float grown, float value, string filled)
        {
            FigureBar bar = PanelStage.Bar(value);
            (bar.Grown, bar.Before) = (grown, 0f);
            string[] expected = filled == null ? new string[0] : new[] { filled + ": 52 48 0" };
            Assert.That(PanelStage.Tops(stage.Paint(bar)), Is.EqualTo(expected));
        }

        [Test]
        public void WhileItGrowsAllGoesByWhatIsShown()
        {
            FigureBar bar = PanelStage.Bar(80f);
            (bar.Grown, bar.Colors, bar.Figures) = (0.5f, BarColors.ByValue, BarFigures.Both);
            Painted painted = stage.Paint(bar);
            Assert.That(PanelStage.Tops(painted), Is.EqualTo(new[] { "0-23: 48 25 0", "23-72: 32 32 32" }));
            Assert.That(painted.Rows, Is.EqualTo(new[] { "296,99 25/100" }));
        }

        private void AssertColours(FigureBar bar, string upper, string lower)
        {
            string[] shades = PanelStage.Shades(stage.Paint(bar));
            Assert.That(shades[0], Does.EndWith(" 0-4: " + upper));
            Assert.That(shades[2], Does.EndWith(" 9-12: " + lower));
        }
    }
}
