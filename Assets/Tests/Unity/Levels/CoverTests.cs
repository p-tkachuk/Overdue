using System.Linq;
using NUnit.Framework;
using Overdue.Maps;
using Overdue.Showing;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>What hides what is behind it, and in which order things are drawn: spec.md, 6.</summary>
    public sealed class CoverTests
    {
        private static readonly Color32 CLEAR_RED = new Color32(255, 0, 0, 0);

        private DrawnLevel level;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            level.Paint("red", 255, 0, 0);
            level.Paint("green", 0, 255, 0);
            level.Paint("blue", 0, 0, 255);
            level.Paint("grey", 100, 100, 100);
        }

        [TearDown]
        public void End() => level.Dispose();

        [Test]
        public void ThroughTheHolesOfAGrateOneSeesWhatIsBehind()
        {
            level.Pictures.Add("grate", MadeUpPictures.Stripes(100, CLEAR_RED, new Color32(0, 255, 0, 255)));
            level.Map.Add(DrawnLevel.Look("grate", Cover.CutOut), DrawnLevel.Wall(50, 50, -50));
            level.Map.Add(DrawnLevel.Look("blue"), DrawnLevel.Wall(100));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.5), 0, 0, 255);
            DrawnLevel.AssertColor(level.At(0.75, 0.5), 0, 255, 0);
        }

        [Test]
        public void AGrateIsThereFromHalfAnAlphaOn()
        {
            level.Paint("less", 0, 255, 0, 120);
            level.Paint("more", 0, 255, 0, 136);
            level.Map.Add(DrawnLevel.Look("less", Cover.CutOut), DrawnLevel.Wall(100, 100, 0));
            level.Map.Add(DrawnLevel.Look("more", Cover.CutOut), DrawnLevel.Wall(100, 0, -100));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.5), 0, 0, 0);
            DrawnLevel.AssertColor(level.At(0.75, 0.5), 0, 255, 0);
        }

        [Test]
        public void ThinBarsDoNotFadeWithTheDistance()
        {
            // One bar of eight pixels: an average would be far below half, and nothing would be left of it.
            level.Pictures.Add("bars", MadeUpPictures.Of(64, 64,
                (across, down) => across % 8 == 0 ? new Color32(0, 255, 0, 255) : new Color32(0, 255, 0, 0)));
            level.Map.Add(DrawnLevel.Look("bars", Cover.CutOut), DrawnLevel.Wall(1000, 1000, -1000, 750, -750));
            level.Draw();
            Assert.That(level.Count(color => color.g > 200), Is.GreaterThan(DrawnLevel.WIDTH * DrawnLevel.HEIGHT / 16));
        }

        [Test]
        public void GlassIsBlendedWithWhatIsBehind()
        {
            level.Paint("glass", 200, 40, 0, 128);
            level.Map.Add(DrawnLevel.Look("glass", Cover.SeeThrough, 0.5f, 0.66f), DrawnLevel.Wall(50));
            level.Map.Add(DrawnLevel.Look("grey"), DrawnLevel.Wall(100));
            level.Draw();

            // A third of it: 128 / 255 * 0.66.
            DrawnLevel.AssertColor(level.Middle, 0.331 * 100 + 0.669 * 100, 0.331 * 20 + 0.669 * 100, 0.669 * 100);
        }

        [Test]
        public void GlassHasLightToo()
        {
            level.Paint("glass", 200, 100, 0, 128);
            level.Map.Add(DrawnLevel.Look("glass", Cover.SeeThrough), DrawnLevel.Wall(50),
                (across, down) => new byte[] { 128, 255, 255 }, (2, 2));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 50, 50, 0);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheFarthestGlassIsDrawnFirst(bool isFarOneFirst)
        {
            level.Paint("glass", 0, 0, 0, 128);
            level.Paint("red glass", 255, 0, 0, 128);
            level.Paint("green glass", 0, 255, 0, 128);
            var panes = new[] { ("red glass", 90f), ("green glass", 60f) };
            foreach ((string picture, float distance) in isFarOneFirst ? panes : panes.Reverse())
            {
                level.Map.Add(DrawnLevel.Look(picture, Cover.SeeThrough), DrawnLevel.Wall(distance));
            }

            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 64, 128, 0);

            // From the other side the panes would be seen from behind; from between them only the red one is left.
            level.Shown.Eye = new Eye(new Vector3(70, 0, 0), Vector3.Zero, 90);
            DrawnLevel.AssertColor(level.Draw().Middle, 128, 0, 0);
        }

        [Test]
        public void HowFarAGlassIsGoesByItsMiddle()
        {
            level.Paint("red glass", 255, 0, 0, 128);
            level.Paint("green glass", 0, 255, 0, 128);

            // The red one is nearer where both are seen, but it is long and its middle is farther away: it is drawn
            // first, and then hides the green one, which lies behind it.
            level.Map.Add(DrawnLevel.Look("green glass", Cover.SeeThrough), DrawnLevel.Wall(100, 20, -20, 20, -20));
            level.Map.Add(DrawnLevel.Look("red glass", Cover.SeeThrough), new[]
            {
                new Vector3(60, 10, 75), new Vector3(60, -300, 75),
                new Vector3(60, -300, -75), new Vector3(60, 10, -75),
            });
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 128, 0, 0);
            DrawnLevel.AssertColor(level.At(0.41, 0.5), 0, 128, 0, 3, "beside the red one");
        }

        [Test]
        public void TheMiddleOfAGlassIsWhatTheMapSaysItIs()
        {
            // The red one stands before the green one, but the map puts its middle behind that: so it is drawn first
            // and hides the green one.
            level.Paint("red glass", 255, 0, 0, 128);
            level.Paint("green glass", 0, 255, 0, 128);
            level.Map.Add(DrawnLevel.Look("green glass", Cover.SeeThrough), DrawnLevel.Wall(100));
            level.Map.Add(DrawnLevel.Look("red glass", Cover.SeeThrough), DrawnLevel.Wall(60),
                middle: new Vector3(120, 0, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 128, 0, 0);
        }

        [Test]
        public void WhereAGlassIsClearItHidesNothing()
        {
            level.Paint("green glass", 0, 255, 0, 128);
            level.Pictures.Add("half", MadeUpPictures.Rows(150, new Color32(255, 0, 0, 128), CLEAR_RED));
            level.Map.Add(DrawnLevel.Look("green glass", Cover.SeeThrough), DrawnLevel.Wall(100, 20, -20, 20, -20));
            level.Map.Add(DrawnLevel.Look("half", Cover.SeeThrough), new[]
            {
                new Vector3(60, 10, 75), new Vector3(60, -300, 75),
                new Vector3(60, -300, -75), new Vector3(60, 10, -75),
            });
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.55, 0.45), 128, 0, 0);
            DrawnLevel.AssertColor(level.At(0.55, 0.55), 0, 128, 0);
        }

        [Test]
        public void ThingsOfOthersAreSortedAmongTheGlasses()
        {
            level.Paint("red glass", 255, 0, 0, 128);
            level.Paint("green glass", 0, 255, 0, 128);
            level.Map.Add(DrawnLevel.Look("red glass", Cover.SeeThrough), DrawnLevel.Wall(100));
            level.Map.Add(DrawnLevel.Look("green glass", Cover.SeeThrough), DrawnLevel.Wall(50));
            level.Prepare();
            using var smoke = new OthersPane(75, new Color(0, 0, 1, 0.5f));
            level.Draw();

            // Red, then blue over it, then green over both.
            DrawnLevel.AssertColor(level.Middle, 32, 128, 64);
        }

        [Test]
        public void AThingOfOthersBehindAGlassIsSeenThroughIt()
        {
            level.Paint("green glass", 0, 255, 0, 128);
            level.Map.Add(DrawnLevel.Look("green glass", Cover.SeeThrough), DrawnLevel.Wall(50));
            level.Map.Add(DrawnLevel.Look("red"), DrawnLevel.Wall(100));
            level.Prepare();
            using var person = new OthersPane(75, new Color(0, 0, 1, 1), OthersPane.SOLID);
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 128, 127);
        }
    }
}
