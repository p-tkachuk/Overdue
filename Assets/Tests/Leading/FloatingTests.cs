using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Where the model of the pointer floats, and how it turns.</summary>
    public sealed class FloatingTests
    {
        private const float CLOSE = 0.01f;
        private const float LENGTH = 900f;

        [Test]
        public void ItStandsNineTenthsOfTheWayToWhatIsMet()
        {
            var sight = new MadeUpSight(Wall(390f));
            Assert.That(Share(sight.Go(200)), Is.EqualTo(0.45f).Within(0.001f));
        }

        [Test]
        public void ItGoesAwayByAFifthOfTheWayInAFrame()
        {
            // It begins a twentieth of the line away, and what it goes to is half of the line.
            var sight = new MadeUpSight(Wall(390f));
            float share = 0.05f;
            for (int frame = 0; frame < 5; frame++)
            {
                share += (0.45f - share) / 5f;
                Assert.That(Share(sight.Frame()), Is.EqualTo(share).Within(0.001f));
            }
        }

        [Test]
        public void ItComesNearAtOnce()
        {
            var sight = new MadeUpSight(Wall(390f));
            sight.Go(200);
            sight.Look(new Vector3(120f, 0f, 60f), Vector3.Zero);
            Vector3 place = sight.Frame().Floating.Place;
            Assert.That(place.X, Is.EqualTo(120f + 0.9f * 270f).Within(0.1f));
        }

        [Test]
        public void ItIsNeverNearerThanATwentiethOfTheLine()
        {
            var sight = new MadeUpSight(Wall(-40f));
            Assert.That(Share(sight.Go(3)), Is.EqualTo(0.05f).Within(0.0001f));
        }

        [Test]
        public void ItKeepsItsDistanceWhileItIsNotThere()
        {
            var sight = new MadeUpSight(Wall(390f));
            sight.Go(200).IsTurning = true;
            sight.Go(10).IsTurning = false;
            Assert.That(Share(sight.Frame()), Is.EqualTo(0.45f).Within(0.001f));
        }

        // The wall that is met, and how large it is then.
        [TestCase(390f, 1.3375f)]
        [TestCase(2000f, 2.125f)]
        [TestCase(-20f, 1f)]
        public void FarAwayItIsLarger(float wall, float scale)
        {
            var sight = new MadeUpSight(Wall(wall));
            Assert.That(sight.Go(200).Floating.Scale, Is.EqualTo(scale).Within(0.001f));
        }

        [Test]
        public void ItFacesTheViewAndTiltsHalfAsMuch()
        {
            var sight = new MadeUpSight();
            sight.Look(Vector3.Zero, new Vector3(30f, 40f, 0f));
            Vector3 angles = sight.Frame().Floating.Angles;
            Assert.That(angles.X, Is.EqualTo(-15f).Within(CLOSE));
            Assert.That(Turned(angles.Y - 220f), Is.EqualTo(0f).Within(CLOSE));
            Assert.That(angles.Z, Is.EqualTo(0f).Within(CLOSE));
        }

        [Test]
        public void OverWhatIsInReachItSpins()
        {
            var sight = new MadeUpSight();
            sight.AddSpeaker(100f);
            for (int frame = 0; frame < 100; frame++)
            {
                float roll = sight.Frame().Floating.Angles.Z;
                Assert.That(Turned(roll - (float)(sight.Clock.Now * 500.0 % 360.0)), Is.EqualTo(0f).Within(1f));
            }
        }

        [Test]
        public void OverWhatIsOutOfReachItSwings()
        {
            var sight = new MadeUpSight();
            sight.AddSpeaker(300f);
            for (int frame = 0; frame < 100; frame++)
            {
                float roll = sight.Frame().Floating.Angles.Z;
                Assert.That(roll, Is.EqualTo((float)(50.0 * Math.Sin(sight.Clock.Now * 6.0))).Within(0.5f));
            }
        }

        [Test]
        public void OverAThingToPickUpItSwingsWithoutAnEntry()
        {
            var sight = new MadeUpSight();
            sight.Add(new Vector3(300f, 0f, 0f), "box", Nature.Pickup);
            Assert.That(sight.Go(10).Floating.Angles.Z, Is.Not.EqualTo(0f).Within(1f));
        }

        // What the pointer moves to the right in the frames, and how it leans after each.
        [TestCase("2 2 2", "0 0 0")]
        [TestCase("3 0 0", "2 0 0")]
        [TestCase("10 10 10", "2 3 4")]
        [TestCase("11 11 11 10", "5 7 9 10")]
        [TestCase("-11 -11 -3 -2 0", "-5 -7 -8 -6 -4")]
        [TestCase("30 30 -2 -3 -11", "5 7 5 0 -5")]
        [TestCase("30 30 -11 0", "5 7 0 0")]
        [TestCase("30 0 0 0", "5 3 1 -1")]
        [TestCase("30 30 30 30 30 30 30 30 30 30 30 30", "5 7 9 11 13 15 17 19 21 23 25 25")]
        public void ItLeansAsThePointerMoves(string moves, string leans)
        {
            var sight = new MadeUpSight();
            sight.Pointer.Place = new Vector2(200f, 240f);
            sight.Frame();
            float[] seen = moves.Split(' ').Select(move => sight.Slide(float.Parse(move)).Floating.Angles.Z).ToArray();
            Assert.That(string.Join(" ", seen.Select(lean => MathF.Round(lean))), Is.EqualTo(leans));
        }

        [Test]
        public void WhereItComesBackDoesNotMakeItLean()
        {
            var sight = new MadeUpSight();
            sight.Frame().IsTurning = true;
            sight.Slide(100f).IsTurning = false;
            Assert.That(sight.Slide(100f).Floating.Angles.Z, Is.EqualTo(0f).Within(CLOSE));
        }

        [Test]
        public void ItLeavesATrailWhenAVariableSaysSo()
        {
            var sight = new MadeUpSight();
            Assert.That(sight.Go(3).Floating.Trail, Is.Empty);
            sight.Settings.Set("gl_cursortrail", "1");
            Vector3 first = sight.Frame().Floating.Place;
            Vector3 second = sight.Slide(50f).Floating.Place;
            Assert.That(sight.Floating.Trail, Is.EqualTo(new[] { second, first }));
            Assert.That(sight.Go(40).Floating.Trail.Count, Is.EqualTo(FloatingPointer.LONGEST_TRAIL));
            Assert.That(sight.Floating.Trail[0], Is.EqualTo(sight.Floating.Place));
            sight.IsTurning = true;
            Assert.That(sight.Frame().Floating.Trail, Is.Empty);
        }

        private static float Share(MadeUpSight sight) =>
            Vector3.Distance(sight.Floating.Place, new Vector3(-MadeUpSight.BEHIND, 0f, 60f)) / LENGTH;

        private static Maps.Solid Wall(float at) =>
            SolidsToPointAt.Block(new Vector3(at, -4000f, -4000f), new Vector3(at + 64f, 4000f, 4000f));

        private static float Turned(float angle) => MathF.IEEERemainder(angle, 360f);
    }
}
