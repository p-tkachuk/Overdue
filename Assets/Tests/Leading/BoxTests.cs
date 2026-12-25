using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>His box, and what happens to who is in something.</summary>
    public sealed class BoxTests
    {
        [Test]
        public void HisBoxIsThatOfTheRecord()
        {
            MadeUpWalk walk = BeforeADuct();
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.Leader.Place.X, Is.LessThan(100f), "He is too high for the duct.");

            walk.Leader.Lowest = new Vector3(-10f, -10f, 0f);
            walk.Leader.Highest = new Vector3(10f, 10f, 24f);
            walk.Go(1f);
            Assert.That(walk.Leader.Place.X, Is.GreaterThan(200f));
        }

        [Test]
        public void ALineOfTheConsoleGivesHimAnotherBox()
        {
            MadeUpWalk walk = BeforeADuct();
            walk.Begin();
            Assert.That(walk.Console.Run("bbox", -10, -10, 0, 10, 10, 24), Is.True);
            Assert.That(walk.Leader.Lowest, Is.EqualTo(new Vector3(-10f, -10f, 0f)));
            Assert.That(walk.Leader.Highest, Is.EqualTo(new Vector3(10f, 10f, 24f)));
            walk.Hold(MadeUpWalk.FORWARD).Go(1.5f);
            Assert.That(walk.Leader.Place.X, Is.GreaterThan(200f));
        }

        [Test]
        public void TheLineDoesNothingWithoutALeader()
        {
            MadeUpWalk walk = BeforeADuct();
            walk.Begin();
            walk.Level.Leader = null;
            Assert.That(() => walk.Console.Run("bbox", -10, -10, 0, 10, 10, 24), Throws.Nothing);
        }

        [Test]
        public void HeClimbsOutOfWhatIsNotHigherThan32()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.AddBody(Vector3.Zero, MadeUpSolids.Block(new Vector3(-50f, -50f, 0f), new Vector3(50f, 50f, 30f)));
            Vector3 place = walk.Go(0.5f).Leader.Place;
            Assert.That(Vector3.Distance(place, new Vector3(0f, 0f, 0.05f)), Is.LessThan(0.2f), "He stays as he is.");

            walk.Hold(MadeUpWalk.FORWARD).Go(0.1f);
            Assert.That(walk.Leader.Place.Z, Is.EqualTo(30f).Within(1f));
        }

        [TestCase(0f)]
        [TestCase(90f)]
        public void HeComesFreeFromWhatHeIsIn(float yaw)
        {
            MadeUpWalk walk = OnOpenGround();
            walk.AddBody(
                Vector3.Zero, MadeUpSolids.Block(new Vector3(-50f, -6f, 0f), new Vector3(50f, 6f, 200f)));
            walk.Yaw = yaw;
            walk.Hold(MadeUpWalk.FORWARD).Go(0.5f);
            Vector3 place = walk.Leader.Place;
            bool isFree = MathF.Abs(place.Y) >= 6f + MadeUpWalk.HALF_WIDTH
                || MathF.Abs(place.X) >= 50f + MadeUpWalk.HALF_WIDTH;
            Assert.That(isFree, Is.True, $"He is at {place}.");
        }

        [Test]
        public void HeGoesThroughWhatIsTooLargeToComeFreeOf()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.AddBody(
                Vector3.Zero, MadeUpSolids.Block(new Vector3(-90f, -90f, 0f), new Vector3(90f, 90f, 300f)));
            walk.Hold(MadeUpWalk.FORWARD).Go(1.5f);
            Assert.That(walk.Leader.Place.X, Is.GreaterThan(90f + MadeUpWalk.HALF_WIDTH));
            Assert.That(walk.Leader.Place.Z, Is.EqualTo(0f).Within(1f), "He does not fall through the ground.");
        }

        [Test]
        public void HeNeverGoesIntoAnythingByHimself()
        {
            var dice = new Random(5);
            var walk = new MadeUpWalk(
                MadeUpSolids.Floor(0f), MadeUpSolids.Wall(20f, 90f), MadeUpSolids.Wall(125f, 110f),
                MadeUpSolids.Wall(250f, 100f),
                MadeUpSolids.Block(new Vector3(-20f, 30f, 0f), new Vector3(9f, 44f, 15f)),
                MadeUpSolids.Ramp(new Vector3(20f, -60f, 0f), new Vector3(60f, -20f, 30f)));
            walk.AddSomebody(new Vector3(-60f, -30f, 0f));
            string[][] ways =
            {
                new[] { MadeUpWalk.FORWARD }, new[] { MadeUpWalk.FORWARD, MadeUpWalk.LEFT }, new[] { MadeUpWalk.BACK },
                new string[0],
            };
            for (int way = 0; way < 400; way++)
            {
                walk.Yaw = dice.Next(360);
                walk.Hold(ways[dice.Next(ways.Length)]);
                walk.FramesPerSecond = dice.Next(20, 150);
                for (int frame = 0; frame < 20; frame++)
                {
                    walk.Frame();
                    Assert.That(walk.IsFree, Is.True, $"way {way}, at {walk.Leader.Place}");
                }
            }
        }

        private static MadeUpWalk OnOpenGround() => new MadeUpWalk(MadeUpSolids.Floor(0f));

        // From X = 100 on there are only 30 units between floor and ceiling.
        private static MadeUpWalk BeforeADuct() => new MadeUpWalk(
            MadeUpSolids.Floor(0f),
            MadeUpSolids.Block(new Vector3(100f, -500f, 30f), new Vector3(900f, 500f, 300f)));
    }
}
