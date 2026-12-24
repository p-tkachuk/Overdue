using System.Linq;
using NUnit.Framework;
using Overdue.Maps;
using Overdue.Showing;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>How faces look that stand still: spec.md, 1 to 4.</summary>
    public sealed class FaceDrawingTests
    {
        private static readonly Color32 RED = new Color32(255, 0, 0, 255);
        private static readonly Color32 GREEN = new Color32(0, 255, 0, 255);
        private static readonly Color32 BLUE = new Color32(0, 0, 255, 255);
        private static readonly Color32 WHITE = new Color32(255, 255, 255, 255);

        private DrawnLevel level;

        private AnisotropicFiltering filteringBefore;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            filteringBefore = QualitySettings.anisotropicFiltering;
        }

        [TearDown]
        public void End()
        {
            QualitySettings.anisotropicFiltering = filteringBefore;
            level.Dispose();
        }

        [Test]
        public void WithoutAnythingThePictureIsBlack()
        {
            level.Draw();
            Assert.That(level.Count(color => color.r + color.g + color.b > 0), Is.Zero);
        }

        [Test]
        public void AWallShowsItsPictureTheRightWayRound()
        {
            level.Pictures.Add("quarters", MadeUpPictures.Quarters(200, RED, GREEN, BLUE, WHITE));
            level.Map.Add(DrawnLevel.Look("quarters"), DrawnLevel.Wall(100, top: 100, bottom: -100));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.25), 255, 0, 0);
            DrawnLevel.AssertColor(level.At(0.75, 0.25), 0, 255, 0);
            DrawnLevel.AssertColor(level.At(0.25, 0.75), 0, 0, 255);
            DrawnLevel.AssertColor(level.At(0.75, 0.75), 255, 255, 255);
        }

        [Test]
        public void APictureIsRepeated()
        {
            // 50 units for one picture, so four of them beside each other and three above each other.
            level.Pictures.Add("quarters", MadeUpPictures.Quarters(50, RED, GREEN, BLUE, WHITE));
            level.Map.Add(DrawnLevel.Look("quarters"), DrawnLevel.Wall(100));
            level.Draw();
            for (int across = 0; across < 4; across++)
            {
                DrawnLevel.AssertColor(level.At((across + 0.25) / 4, 0.25 / 3), 255, 0, 0);
                DrawnLevel.AssertColor(level.At((across + 0.75) / 4, 2.75 / 3), 255, 255, 255);
            }
        }

        [Test]
        public void ColoursStayAsTheyAreInThePicture()
        {
            level.Map.Add(DrawnLevel.Look(level.Paint("dark", 40, 100, 200)), DrawnLevel.Wall(100));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 40, 100, 200, 1);
        }

        [Test]
        public void TheBrightnessIsMultiplied()
        {
            level.Map.Add(DrawnLevel.Look(level.Paint("dark", 40, 100, 200), brightness: 0.5f), DrawnLevel.Wall(100));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 20, 50, 100, 1);
        }

        [Test]
        public void TheLightIsMultipliedToo()
        {
            level.Map.Add(DrawnLevel.Look(level.Paint("dark", 200, 100, 200)), DrawnLevel.Wall(100),
                (across, down) => new byte[] { 128, 255, 0 }, (3, 3));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 100, 100, 0);
        }

        [Test]
        public void LightLiesOnTheWallTheRightWayRoundAndGoesEvenly()
        {
            // Red goes up from left to right, green from top to bottom.
            level.Map.Add(DrawnLevel.Look(level.Paint("white", 255, 255, 255)), DrawnLevel.Wall(100),
                (across, down) => new[] { (byte)(across * 50), (byte)(down * 60), (byte)0 }, (6, 4));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.1, 0.1), 25, 18, 0, 4);
            DrawnLevel.AssertColor(level.At(0.5, 0.1), 125, 18, 0, 4);
            DrawnLevel.AssertColor(level.At(0.5, 0.9), 125, 162, 0, 4);
            DrawnLevel.AssertColor(level.At(0.9, 0.5), 225, 90, 0, 4);
        }

        [TestCase(0f)]
        [TestCase(0.45f)]
        public void NoFaceShowsTheLightOfAnother(float beyond)
        {
            // 48 tiles beside each other, by turns bright and dark, each with its light right up to its rim.
            Surface look = DrawnLevel.Look(level.Paint("white", 255, 255, 255));
            for (int tile = 0; tile < 48; tile++)
            {
                byte bright = (byte)(tile % 2 == 0 ? 250 : 20);
                float left = 96 - tile * 4;
                level.Map.Add(look, DrawnLevel.Wall(100, left, left - 4),
                    (across, down) => new[] { bright, bright, bright }, (1 + tile % 3, 2 + tile % 4), beyond: beyond);
            }

            level.Draw();
            for (int column = 4; column < 156; column++)
            {
                byte red = level.At(column, 60).r;
                Assert.That(red, Is.InRange(18, 22).Or.InRange(247, 252), $"in column {column}");
            }
        }

        [Test]
        public void AFaceIsSeenFromItsFrontOnly()
        {
            level.Map.Add(DrawnLevel.Look(level.Paint("red", 255, 0, 0)), DrawnLevel.Wall(100).Reverse().ToArray());
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 0, 0);
        }

        [Test]
        public void TheNearerFaceHidesTheOther()
        {
            level.Map.Add(DrawnLevel.Look(level.Paint("red", 255, 0, 0)), DrawnLevel.Wall(50, 25, 0));
            level.Map.Add(DrawnLevel.Look(level.Paint("green", 0, 255, 0)), DrawnLevel.Wall(100));
            level.Map.Add(DrawnLevel.Look("red"), DrawnLevel.Wall(150, -50, -100));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.4, 0.5), 255, 0, 0);
            DrawnLevel.AssertColor(level.At(0.1, 0.5), 0, 255, 0);
            DrawnLevel.AssertColor(level.At(0.8, 0.5), 0, 255, 0);
        }

        [Test]
        public void APictureIsBlendedBetweenItsPixels()
        {
            // Four pixels on the whole wall, 50 units each.
            level.Pictures.Add("stripes", MadeUpPictures.Stripes(4, Color.black, WHITE, WHITE, Color.black));
            var face = level.Map.Add(DrawnLevel.Look("stripes"), DrawnLevel.Wall(100));
            Assert.That(face.Corners[1].OnPicture.X, Is.EqualTo(200f));
            level.Shown.Eye = new Eye(new Vector3(98, 98, 0), Vector3.Zero, 90);
            level.Draw();

            // Now 4 units fill the picture, from 100 to 96: the four pixels.
            Assert.That(level.At(0.25, 0.5).r, Is.InRange(120, 136), "between the first two");
            Assert.That(level.At(0.375, 0.5).r, Is.GreaterThan(245), "in the middle of the second");
        }

        [Test]
        public void FarAwayAPictureIsSeenAsItsAverage()
        {
            level.Pictures.Add("fine", MadeUpPictures.Of(64, 64,
                (across, down) => (across + down) % 2 == 0 ? WHITE : (Color32)Color.black));
            level.Map.Add(DrawnLevel.Look("fine"), DrawnLevel.Wall(2000, 2000, -2000, 1500, -1500));
            level.Draw();
            Assert.That(level.Count(color => color.r < 118 || color.r > 137), Is.Zero);
        }

        [Test]
        public void FromOneSmallerCopyToTheNextItGoesEvenly()
        {
            // Halfway between the first smaller copy, whose stripes are a pixel wide, and the second, which is grey.
            // With the filtering for slants the graphics card goes evenly whatever the texture says.
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            level.Pictures.Add("fine", MadeUpPictures.Of(64, 64,
                (across, down) => across % 4 < 2 ? WHITE : (Color32)Color.black));
            float distance = Mathf.Pow(2, 1.5f) * DrawnLevel.WIDTH / 2;
            level.Map.Add(DrawnLevel.Look("fine"),
                DrawnLevel.Wall(distance, distance, -distance, distance * 0.75f, -distance * 0.75f));
            level.Draw();
            int[] reds = Enumerable.Range(0, DrawnLevel.WIDTH).Select(column => (int)level.At(column, 60).r).ToArray();
            Assert.That(reds.Max(), Is.InRange(160, 205));
            Assert.That(reds.Min(), Is.InRange(50, 95));
        }

        [Test]
        public void HowSharpItIsAtASlantIsThePlayersChoice()
        {
            // A floor with stripes that lead away.
            level.Pictures.Add("fine", MadeUpPictures.Of(64, 64,
                (across, down) => across % 8 < 4 ? WHITE : (Color32)Color.black));
            level.Map.Add(DrawnLevel.Look("fine"), new[]
            {
                new Vector3(1000, 100, -20), new Vector3(1000, -100, -20),
                new Vector3(10, -100, -20), new Vector3(10, 100, -20),
            });
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            int blurred = level.Draw().Count(color => color.r > 60 && color.r < 195);
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            int stillBlurred = level.Draw().Count(color => color.r > 60 && color.r < 195);
            Assert.That(stillBlurred, Is.LessThan(blurred * 0.8));
        }

        [Test]
        public void WhereThereIsNoPictureTheOneForMissingOnesStands()
        {
            level.Map.Add(DrawnLevel.Look("nowhere"), DrawnLevel.Wall(100));
            level.Shown.Eye = new Eye(new Vector3(98, 98, 73), Vector3.Zero, 90);
            level.Draw();

            // Two pixels across, in squares: no colour between them.
            int magenta = level.Count(color => color.r > 250 && color.g < 5 && color.b > 250);
            int black = level.Count(color => color.r < 5 && color.g < 5 && color.b < 5);
            Assert.That(magenta, Is.InRange(8000, 11000));
            Assert.That(magenta + black, Is.EqualTo(DrawnLevel.WIDTH * DrawnLevel.HEIGHT));
        }

        [Test]
        public void PicturesTakeTurns()
        {
            level.Paint("first", 255, 0, 0);
            level.Paint("second", 0, 255, 0);
            level.Paint("third", 0, 0, 255);
            var look = new Surface(new[] { "first", "second", "third" }, 5f, Cover.Solid, 1f, 1f, 0f, false, 0f, false);
            level.Map.Add(look, DrawnLevel.Wall(100));

            // Two tenths of a second each.
            DrawnLevel.AssertColor(level.Draw(0.5f).Middle, 255, 0, 0);
            level.Level.Ticks = 2;
            DrawnLevel.AssertColor(level.Draw(0.1f).Middle, 0, 255, 0);
            level.Level.Ticks = 5;
            DrawnLevel.AssertColor(level.Draw(0.9f).Middle, 0, 0, 255);
            level.Level.Ticks = 6;
            DrawnLevel.AssertColor(level.Draw(0.1f).Middle, 255, 0, 0);
        }

        [Test]
        public void ADriftingPictureMovesToItsRight()
        {
            level.Pictures.Add("stripes", MadeUpPictures.Stripes(100, RED, GREEN, BLUE, WHITE));
            level.Map.Add(DrawnLevel.Look("stripes", drift: 0.5f), DrawnLevel.Wall(100, 50, -50));

            // After a second and a half the picture has moved by three quarters of itself.
            level.Level.Ticks = 14;
            level.Draw(1f);
            DrawnLevel.AssertColor(level.At(0.25 + 0.5 * 0.125, 0.5), 0, 255, 0);
            DrawnLevel.AssertColor(level.At(0.25 + 0.5 * 0.375, 0.5), 0, 0, 255);
            DrawnLevel.AssertColor(level.At(0.25 + 0.5 * 0.875, 0.5), 255, 0, 0);
        }

        [Test]
        public void LightThatChangesIsPaintedAnewAndNoOther()
        {
            Surface look = DrawnLevel.Look(level.Paint("white", 255, 255, 255));
            Face left = level.Map.Add(look, DrawnLevel.Wall(100, 100, 0), (a, d) => new byte[] { 200, 0, 0 }, (5, 5));
            level.Map.Add(look, DrawnLevel.Wall(100, 0, -100), (a, d) => new byte[] { 0, 200, 0 }, (5, 5));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.5), 200, 0, 0);
            Assert.That(level.Map.LitBy, Is.SameAs(level.Level.Lights));

            int paints = level.Map.Paints;
            level.Draw();
            Assert.That(level.Map.Paints, Is.EqualTo(paints), "Nothing has changed.");

            level.Map.ChangeLight(left, (a, d) => new byte[] { 0, 0, 100 });
            level.Draw();
            Assert.That(level.Map.Paints, Is.EqualTo(paints + 1));
            DrawnLevel.AssertColor(level.At(0.25, 0.5), 0, 0, 100);
            DrawnLevel.AssertColor(level.At(0.75, 0.5), 0, 200, 0);
        }

        [Test]
        public void AFaceWithoutTrianglesShowsNothingAndHarmsNothing()
        {
            // One before a wall with its look, one that is the only one with its look, and one that is seen through.
            Surface look = DrawnLevel.Look(level.Paint("green", 0, 255, 0));
            level.Map.AddWithoutTriangles(look, DrawnLevel.Wall(50));
            level.Map.Add(look, DrawnLevel.Wall(100, 100, 0), (a, d) => new byte[] { 200, 200, 200 }, (3, 3));
            level.Map.AddWithoutTriangles(DrawnLevel.Look(level.Paint("red", 255, 0, 0)), DrawnLevel.Wall(50));
            level.Map.AddWithoutTriangles(DrawnLevel.Look("red", Cover.SeeThrough), DrawnLevel.Wall(50));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.5), 0, 200, 0);
            DrawnLevel.AssertColor(level.At(0.75, 0.5), 0, 0, 0);
        }
    }
}
