using NUnit.Framework;
using Overdue.Maps;
using Overdue.Showing;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>Pictures that move, on faces: spec.md, 3 and 4.</summary>
    public sealed class MovingPictureTests
    {
        private DrawnLevel level;

        [SetUp]
        public void Begin() => level = new DrawnLevel();

        [TearDown]
        public void End() => level.Dispose();

        [Test]
        public void AMovingPictureMovesOnWithTheTimeOfTheLevel()
        {
            var moving = new MadeUpPictures.Brightening();
            level.Pictures.Add("moving", moving.Still());
            level.Map.Add(DrawnLevel.Look("moving"), DrawnLevel.Wall(100, 100, 0));
            level.Map.Add(DrawnLevel.Look("moving", brightness: 0.5f), DrawnLevel.Wall(100, 0, -100));
            DrawnLevel.AssertColor(level.Draw().At(0.25, 0.5), 50, 50, 50);
            level.Level.Ticks = 10;
            level.Draw(0.5f);
            DrawnLevel.AssertColor(level.At(0.25, 0.5), 155, 155, 155);
            DrawnLevel.AssertColor(level.At(0.75, 0.5), 77, 77, 77);
            Assert.That(moving.Starts, Is.EqualTo(1), "One for the whole level.");
        }

        [Test]
        public void AMovingPictureThatIsNotSeenStandsStill()
        {
            var moving = new MadeUpPictures.Brightening();
            level.Pictures.Add("moving", moving.Still());
            Face face = level.Map.Add(DrawnLevel.Look("moving"), DrawnLevel.Wall(100));
            level.Draw();
            level.Map.Unseen.Add(face.Number);
            level.Draw();
            int moves = moving.Moves;
            level.Level.Ticks = 10;
            level.Draw();
            Assert.That(moving.Moves, Is.EqualTo(moves));

            // It goes on from where it stood, and does not make up for the time.
            level.Map.Unseen.Clear();
            level.Draw();
            level.Level.Ticks = 15;
            level.Draw();
            DrawnLevel.AssertColor(level.Draw().Middle, 100, 100, 100, 12);
        }

        [TestCase(Cover.CutOut, false)]
        [TestCase(Cover.SeeThrough, false)]
        [TestCase(Cover.Solid, true)]
        [TestCase(Cover.SeeThrough, true)]
        public void ItMovesOnEveryKindOfFace(Cover cover, bool isWater)
        {
            level.Pictures.Add("moving", new MadeUpPictures.Brightening().Still());
            level.Map.Add(
                new Surface(new[] { "moving" }, 0f, cover, 1f, 1f, 0f, isWater, 0f, false), DrawnLevel.Wall(100));
            DrawnLevel.AssertColor(level.Draw().Middle, 50, 50, 50);
            level.Level.Ticks = 10;
            DrawnLevel.AssertColor(level.Draw().Middle, 150, 150, 150);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ItSaysWhetherItIsBlendedBetweenItsPixels(bool isSmooth)
        {
            level.Pictures.Add("squares", MadeUpPictures.Unmoved(
                MadeUpPictures.Quarters(2, Color.white, Color.black, Color.black, Color.white), isSmooth));
            level.Map.Add(DrawnLevel.Look("squares"), DrawnLevel.Wall(100));

            // From near, so that four by three pixels of the picture fill the view.
            level.Shown.Eye = new Eye(new Vector3(98, 98, 73), Vector3.Zero, 90);
            level.Draw();
            int between = level.Count(color => color.r > 5 && color.r < 250);
            Assert.That(between, isSmooth ? Is.GreaterThan(10000) : Is.EqualTo(0));
        }
    }
}
