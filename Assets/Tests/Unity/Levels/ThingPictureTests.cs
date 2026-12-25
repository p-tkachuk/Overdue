using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Showing;
using UnityEngine;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>
    /// How the picture of a pass lies on a model and moves: spec.md, 4. A pane of 40 by 30 stands 50 units ahead of the
    /// eye, where it takes up the middle of the picture: two fifths of its width and of its height.
    /// </summary>
    public sealed class ThingPictureTests
    {
        private static readonly Vector3 PLACE = new Vector3(50, 0, 0);

        // The normal that throws the eye's look to the left, and the one that throws it upwards.
        private static readonly Vector3 TO_LEFT = Vector3.Normalize(new Vector3(-1, 1, 0));
        private static readonly Vector3 UPWARDS = Vector3.Normalize(new Vector3(-1, 0, 1));

        // Places on the picture are told by colours, which are blended from pixel to pixel.
        private const int CLOSE = 6;

        private DrawnLevel level;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            level.Pictures.Add("places", MadeUpPictures.Places());
        }

        [TearDown]
        public void End() => level.Dispose();

        [Test]
        public void ThePictureLiesOnItAsItsCornersSay()
        {
            level.AddThing(MadeUpModel.Showing("places"), PLACE);
            level.Draw();
            AssertPlace(level.Middle, 0.5, 0.5);
            AssertPlace(level.At(0.4, 0.4), 0.25, 0.25);
            AssertPlace(level.At(0.6, 0.4), 0.75, 0.25);
            AssertPlace(level.At(0.4, 0.6), 0.25, 0.75);
            Assert.That(level.At(0.29, 0.5).r + level.At(0.29, 0.5).g, Is.Zero, "beside it");
        }

        // ---- How the picture lies

        [Test]
        public void ABallMirrorsByTheEyeAndTheNormal()
        {
            AssertMirrored(Layout.Ball, -Vector3.UnitX, 0.5, 0.5);
            AssertMirrored(Layout.Ball, TO_LEFT, 0.146, 0.5);
            AssertMirrored(Layout.Ball, UPWARDS, 0.5, 0.146);
        }

        [Test]
        public void ABallTurnsWithTheEye()
        {
            // Its left side is up now.
            level.Shown.Eye = new Eye(Vector3.Zero, new Vector3(0, 0, 90), 90);
            AssertMirrored(Layout.Ball, UPWARDS, 0.146, 0.5);
        }

        [Test]
        public void TheHalvesMirrorByTheMapAndNotByTheEye()
        {
            AssertMirrored(Layout.HalfAhead, TO_LEFT, 0.9375, 0.5);
            AssertMirrored(Layout.HalfAhead, UPWARDS, 0.5, 0.0625);
            AssertMirrored(Layout.HalfBehind, TO_LEFT, 0.0625, 0.5);
            AssertMirrored(Layout.HalfBehind, UPWARDS, 0.5, 0.0625);
            AssertMirrored(Layout.HalfBehind, -Vector3.UnitX, 0.5, 0.5);
            level.Shown.Eye = new Eye(Vector3.Zero, new Vector3(0, 0, 90), 90);
            AssertMirrored(Layout.HalfAhead, UPWARDS, 0.5, 0.0625);
        }

        [Test]
        public void AHalfLeavesOutWhatMirrorsTheOther()
        {
            Assert.That(Mirror(Layout.HalfAhead, -Vector3.UnitX), Is.EqualTo(0));
            Assert.That(Mirror(Layout.HalfBehind, new Vector3(-0.5f, 0.866f, 0)), Is.EqualTo(0));
            Assert.That(Mirror(Layout.HalfAhead, new Vector3(-0.5f, 0.866f, 0)), Is.GreaterThan(0));
        }

        [Test]
        public void TheScaleDoesNotTurnTheNormals()
        {
            Entity thing = Mirroring(Layout.Ball, TO_LEFT);
            thing.Look.Scale = new Vector3(1, 4, 1);
            level.Draw();
            AssertPlace(level.Middle, 0.146, 0.5);
        }

        [TestCase(true, 0.2, 0.2)]
        [TestCase(false, 1, 1)]
        public void BeyondItsRimAPictureIsRepeatedOrNot(bool isRepeated, double across, double down)
        {
            // Moved on by 0.7, so that the middle shows 1.2.
            Entity thing = level.AddThing(MadeUpModel.With(new Pass("places", isRepeated: isRepeated)), PLACE);
            thing.Look.Drift = new Vector2(0.7f, 0.7f);
            level.Level.Ticks = 10;
            level.Draw();
            AssertPlace(level.Middle, across, down);
        }

        // ---- What moves

        [Test]
        public void AThingsDriftGoesByTheTimeInTheLevel()
        {
            Entity thing = level.AddThing(MadeUpModel.Showing("places"), PLACE);
            thing.Look.Drift = new Vector2(0.1f, -0.05f);
            level.Level.Ticks = 20;
            level.Draw(0.5f);
            AssertPlace(level.Middle, 0.705, 0.3975);

            // Ten hours later, and just as evenly.
            level.Level.Ticks = 360020;
            level.Draw(0.5f);
            AssertPlace(level.Middle, 0.705, 0.3975);
        }

        [Test]
        public void APassDriftsWhileItIsDrawnAndByATenthOfASecondAtMost()
        {
            Entity thing = level.AddThing(
                MadeUpModel.With(new Pass("places", drift: new Vector2(0.5f, 0))), PLACE);
            level.Draw();
            AssertPlace(level.Middle, 0.5, 0.5);
            Run(2);
            AssertPlace(level.Middle, 0.6, 0.5);

            // Whether the frame counts in which it goes or comes is open.
            thing.Look.IsHidden = true;
            Run(5);
            thing.Look.IsHidden = false;
            level.Draw();
            double stoodAt = level.Middle.r / 255.0;
            Assert.That(stoodAt, Is.InRange(0.57, 0.73));
            level.Level.Ticks += 50;
            level.Draw();
            AssertPlace(level.Middle, stoodAt + 0.05, 0.5);
        }

        [Test]
        public void ThingsWithTheSamePassDriftTogether()
        {
            MadeUpModel model = MadeUpModel.With(new Pass("places", drift: new Vector2(1f, 0)));
            Entity first = level.AddThing(model, PLACE);
            level.Draw();
            Run(2);
            first.Look.IsHidden = true;
            level.AddThing(model, PLACE);
            level.Draw();
            AssertPlace(level.Middle, 0.7, 0.5);
        }

        [Test]
        public void DriftIsAddedToWhatIsMirrored()
        {
            Entity thing = Mirroring(Layout.Ball, -Vector3.UnitX);
            thing.Look.Drift = new Vector2(0.02f, 0.03f);
            level.Level.Ticks = 100;
            level.Draw();
            AssertPlace(level.Middle, 0.7, 0.8);
        }

        [Test]
        public void APictureThatMovesIsTheSameOnWallsAndThings()
        {
            var moving = new MadeUpPictures.Brightening();
            level.Pictures.Add("moving", moving.Still());
            level.Map.Add(DrawnLevel.Look("moving"), DrawnLevel.Wall(100));
            Entity thing = level.AddThing(MadeUpModel.Showing("moving"), PLACE);
            level.Draw();
            level.Level.Ticks = 5;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 100, 100, 100);
            DrawnLevel.AssertColor(level.At(0.1, 0.1), 100, 100, 100);
            Assert.That(moving.Starts, Is.EqualTo(1));

            // It goes on for the thing alone, too.
            level.Map.Unseen.Add(0);
            level.Level.Ticks = 10;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 150, 150, 150);
            thing.Look.IsHidden = true;
            level.Level.Ticks = 15;
            level.Draw();
            int moves = moving.Moves;
            level.Level.Ticks = 20;
            level.Draw();
            Assert.That(moving.Moves, Is.EqualTo(moves), "Nobody sees it.");
        }

        // As above. The wall behind it has the same picture, and what a pass says does not count for it.
        [TestCase(true, true, 0.2, 0.2)]
        [TestCase(true, false, 1, 1)]
        [TestCase(false, true, 1, 1)]
        public void AMovingPictureIsRepeatedWhereBothSaySo(bool byItself, bool byPass, double across, double down)
        {
            level.Pictures.Add("moving", MadeUpPictures.Unmoved(MadeUpPictures.Places(), true, byItself));
            level.Map.Add(DrawnLevel.Look("moving"), DrawnLevel.Wall(100));
            Entity thing = level.AddThing(MadeUpModel.With(new Pass("moving", isRepeated: byPass)), PLACE);
            level.Draw();
            Color32 wall = level.At(0.1, 0.1);
            thing.Look.Drift = new Vector2(0.7f, 0.7f);
            level.Level.Ticks = 10;
            level.Draw();
            AssertPlace(level.Middle, across, down);
            DrawnLevel.AssertColor(level.At(0.1, 0.1), wall.r, wall.g, wall.b);
        }

        [Test]
        public void SeenFromAfarAPictureHasSmallerCopies()
        {
            level.Pictures.Add("fine", MadeUpPictures.Of(64, 64, (across, down) => (across + down) % 2 == 0
                ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0)));
            level.AddThing(MadeUpModel.With(new Pass("fine")), new Vector3(400, 0, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 128, 128, 128, 10);
        }

        // Ticks, each drawn once.
        private void Run(int ticks)
        {
            for (int tick = 0; tick < ticks; tick++)
            {
                level.Level.Ticks++;
                level.Draw();
            }
        }

        private Entity Mirroring(Layout layout, Vector3 normal)
        {
            MadeUpModel model = new MadeUpModel { Normal = normal }.Add(
                new Skin(new[] { new Pass("places", layout: layout) }, false), 4, 3);
            return level.AddThing(model, PLACE);
        }

        // What is in the middle of the picture then: how red and green it is together.
        private int Mirror(Layout layout, Vector3 normal)
        {
            Entity thing = Mirroring(layout, normal);
            level.Draw();
            level.Level.Remove(thing);
            return level.Middle.r + level.Middle.g;
        }

        private void AssertMirrored(Layout layout, Vector3 normal, double across, double down)
        {
            Mirror(layout, normal);
            AssertPlace(level.Middle, across, down);
        }

        private static void AssertPlace(Color32 color, double across, double down) =>
            DrawnLevel.AssertColor(color, across * 255, down * 255, 0, CLOSE);
    }
}
