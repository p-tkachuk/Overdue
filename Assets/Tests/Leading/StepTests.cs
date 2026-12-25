using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>Steps, stairs, slopes and ledges.</summary>
    public sealed class StepTests
    {
        private const float FAR = 4000f;

        [TestCase(1f, 30)]
        [TestCase(12f, 60)]
        [TestCase(17.9f, 60)]
        [TestCase(17.9f, 200)]
        public void HeGoesUpAStepWithoutSlowingDown(float height, int framesPerSecond)
        {
            MadeUpWalk walk = BeforeAStep(height);
            walk.FramesPerSecond = framesPerSecond;
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.Leader.Place.Z, Is.EqualTo(height).Within(0.2f));
            Assert.That(walk.Leader.Place.X, Is.GreaterThan(220f));
            Assert.That(walk.IsOnGround, Is.True);
        }

        [TestCase(18.5f)]
        [TestCase(24f)]
        [TestCase(200f)]
        public void AHigherStepIsAWall(float height)
        {
            MadeUpWalk walk = BeforeAStep(height);
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.Leader.Place.X, Is.EqualTo(100f - MadeUpWalk.HALF_WIDTH).Within(0.2f));
            Assert.That(walk.Leader.Place.Z, Is.LessThan(1f));
        }

        [Test]
        public void HeWalksUpAStepToo()
        {
            MadeUpWalk walk = BeforeAStep(16f);
            walk.Hold(MadeUpWalk.FORWARD, MadeUpWalk.SLOWLY).Go(2f);
            Assert.That(walk.Leader.Place.Z, Is.EqualTo(16f).Within(0.2f));
        }

        [Test]
        public void HeStepsAsHighAsTheRoomOverHisHeadLetsHim()
        {
            var walk = new MadeUpWalk(
                MadeUpSolids.Floor(0f), Block(100f, 1000f, 0f, 2f), Block(50f, 1000f, 72f, 100f));
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.Leader.Place.X, Is.GreaterThan(200f));
            Assert.That(walk.Leader.Place.Z, Is.EqualTo(2f).Within(0.2f));
        }

        [Test]
        public void HeDoesNotGoUpWhereHisHeadHasNoRoom()
        {
            var walk = new MadeUpWalk(
                MadeUpSolids.Floor(0f), Block(100f, 1000f, 0f, 12f), Block(50f, 1000f, 72f, 100f));
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.Leader.Place.X, Is.LessThan(100f));
        }

        [Test]
        public void HeRunsUpAndDownStairsAtFullSpeed()
        {
            Solid[] stairs = Enumerable.Range(0, 30)
                .Select(step => Block(100f + step * 24f, 5000f, -50f, 14f + step * 14f)).ToArray();
            var walk = new MadeUpWalk(stairs.Append(MadeUpSolids.Floor(0f)).ToArray());
            walk.Hold(MadeUpWalk.FORWARD).Go(0.8f);
            Assert.That(walk.Pace(1f), Is.EqualTo(240f).Within(6f));
            Assert.That(walk.Leader.Place.Z, Is.GreaterThan(150f));

            walk.Hold(MadeUpWalk.BACK).Go(0.4f);
            float before = walk.Leader.Place.X;
            for (int frame = 0; frame < 60; frame++)
            {
                Assert.That(walk.Frame().IsOnGround, Is.True, "He does not fall from step to step.");
            }

            Assert.That(before - walk.Leader.Place.X, Is.EqualTo(240f).Within(6f));
        }

        [TestCase(20f)]
        [TestCase(44f)]
        public void HeGoesUpAndDownASlopeAsOnTheLevel(float angle)
        {
            MadeUpWalk walk = BeforeASlope(angle);
            walk.Hold(MadeUpWalk.FORWARD).Go(0.8f);
            Assert.That(walk.Pace(0.5f), Is.EqualTo(240f).Within(6f));
            Assert.That(walk.Leader.Place.Z, Is.GreaterThan(50f));

            Vector3 rest = walk.Hold().Go(0.5f).Leader.Place;
            Assert.That(Vector3.Distance(walk.Go(1f).Leader.Place, rest), Is.LessThan(0.01f), "He stands on it.");

            walk.Hold(MadeUpWalk.BACK).Go(0.2f);
            for (int frame = 0; frame < 20; frame++)
            {
                Assert.That(walk.Frame().IsOnGround, Is.True);
            }
        }

        [TestCase(47f)]
        [TestCase(60f)]
        [TestCase(75f)]
        public void ASteeperSlopeIsAWall(float angle)
        {
            MadeUpWalk walk = BeforeASlope(angle);
            walk.Hold(MadeUpWalk.FORWARD).Go(2f);
            Assert.That(walk.Leader.Place.Z, Is.LessThan(20f));
        }

        [Test]
        public void HeSlipsDownASteeperSlope()
        {
            MadeUpWalk walk = BeforeASlope(60f);
            walk.At(700f, 0f, 1066f);
            for (int frame = 0; frame < 20; frame++)
            {
                Assert.That(walk.Frame().IsOnGround, Is.False);
            }

            Assert.That(walk.Go(1f).Leader.Place.Z, Is.LessThan(1055f));
        }

        [TestCase(0f)]
        [TestCase(14f)]
        public void HeRunsOnOverALowEdgeThatHeMeetsAsHeFalls(float height)
        {
            // He is in the air for 16 units of the gap, and has fallen by about 2 when he comes to its other side.
            var walk = new MadeUpWalk(Block(-1000f, 100f, -500f, 0f), Block(140f, 1000f, -500f, height));
            walk.Hold(MadeUpWalk.FORWARD).GoUntil(() => walk.Leader.Place.X > 100f + MadeUpWalk.HALF_WIDTH + 8f);
            Assert.That(walk.IsOnGround, Is.False);
            Assert.That(walk.Pace(0.5f), Is.GreaterThan(225f));
            Assert.That(walk.Leader.Place.Z, Is.EqualTo(height).Within(0.2f));
        }

        [TestCase(8f)]
        [TestCase(30f)]
        [TestCase(45f)]
        public void HeStepsDownALowLedgeAtOnce(float height)
        {
            MadeUpWalk walk = BeforeALedge(height);
            walk.Hold(MadeUpWalk.FORWARD);
            walk.GoUntil(() => walk.Leader.Place.X > 100f + MadeUpWalk.HALF_WIDTH + 1f);
            walk.Frame();
            Assert.That(walk.Leader.Place.Z, Is.EqualTo(-height).Within(0.2f));
            Assert.That(walk.IsOnGround, Is.True);
            Assert.That(walk.Pace(0.5f), Is.EqualTo(240f).Within(6f));
        }

        [TestCase(60f, 0.2f)]
        [TestCase(100f, 0.37f)]
        [TestCase(300f, 0.8f)]
        public void HeFallsFromAHigherOne(float height, float seconds)
        {
            MadeUpWalk walk = BeforeALedge(height);
            walk.Hold(MadeUpWalk.FORWARD).Go(0.1f);
            walk.GoUntil(() => !walk.IsOnGround);
            float edge = walk.Leader.Place.X;
            Assert.That(edge, Is.EqualTo(100f + MadeUpWalk.HALF_WIDTH).Within(4.5f), "All of him is over the edge.");
            Assert.That(walk.GoUntil(() => walk.IsOnGround), Is.EqualTo(seconds).Within(0.05f));
            Assert.That(walk.Leader.Place.Z, Is.EqualTo(-height).Within(0.2f));
            Assert.That(walk.Leader.Place.X - edge, Is.EqualTo(240f * seconds).Within(15f), "He keeps his speed.");
            Assert.That(walk.Leader.Velocity.Z, Is.EqualTo(0f));
        }

        [Test]
        public void HeFallsFasterAndFaster()
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(-3000f));
            walk.At(0f, 0f, 0f).Go(1f);
            Assert.That(walk.Leader.Velocity.Z, Is.EqualTo(-800f).Within(20f));
            Assert.That(walk.Leader.Place.Z, Is.EqualTo(-400f).Within(20f));
        }

        [Test]
        public void InTheAirTheKeysMoveHimLittle()
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(-3000f));
            walk.At(0f, 0f, 0f).Hold(MadeUpWalk.FORWARD).Go(0.5f);
            Assert.That(walk.Leader.Velocity.X, Is.EqualTo(120f).Within(12f));
            walk.Hold().Go(0.25f);
            Assert.That(walk.Leader.Velocity.X, Is.EqualTo(120f).Within(12f), "Nothing slows him there.");
        }

        [Test]
        public void HeCanStandOnAnEdge()
        {
            MadeUpWalk walk = BeforeALedge(500f);
            walk.At(100f + MadeUpWalk.HALF_WIDTH - 1f, 0f).Go(1f);
            Assert.That(walk.Leader.Place.Z, Is.EqualTo(0f).Within(0.2f));
            Assert.That(walk.IsOnGround, Is.True);
        }

        [Test]
        public void WhoIsThrownUpwardsRisesAndComesDown()
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(0f));
            walk.Go(0.2f).Run.Throw(new Vector3(100f, 0f, 400f));
            Assert.That(walk.Frame().IsOnGround, Is.False);
            walk.GoUntil(() => walk.Leader.Velocity.Z < 0f);
            Assert.That(walk.Leader.Place.Z, Is.EqualTo(100f).Within(8f));
            walk.GoUntil(() => walk.IsOnGround);
            Assert.That(walk.Leader.Place.X, Is.EqualTo(90f).Within(15f));
        }

        [Test]
        public void ABeltCarriesHimAsLongAsHeTouchesIt()
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(0f));
            Entity belt = walk.AddZone(new Vector3(-50f, -50f, 0f), new Vector3(300f, 50f, 10f));
            walk.Movers.WhenTouched = zone => walk.Run.Throw(new Vector3(100f, 0f, 0f));
            walk.Go(0.5f);
            Assert.That(walk.Pace(1f), Is.EqualTo(92f).Within(9f));
            Assert.That(walk.Movers.Touched, Is.EqualTo(new[] { belt }));
            Assert.That(walk.IsOnGround, Is.True);

            walk.Go(3f);
            Assert.That(walk.Leader.Place.X, Is.EqualTo(322f).Within(6f), "Behind it he comes to rest.");
        }

        [Test]
        public void AirLiftsHimAsLongAsHeIsInIt()
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(0f));
            walk.AddZone(new Vector3(-50f, -50f, 0f), new Vector3(50f, 50f, 300f));
            walk.Movers.WhenTouched = zone => walk.Run.Throw(new Vector3(0f, 0f, 200f));
            walk.Go(0.5f);
            Assert.That(walk.Leader.Place.Z, Is.EqualTo(95f).Within(8f));
            walk.Go(3f);
            Assert.That(walk.Leader.Place.Z, Is.InRange(290f, 335f), "He floats where it ends.");
        }

        [Test]
        public void WhoDrivesHimIsNotDisturbedByAThrow()
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(0f));
            walk.Go(0.1f).Leader.Take(Driver.Scene);
            Vector3 place = walk.Leader.Place;
            walk.Run.Throw(new Vector3(0f, 0f, 500f));
            Assert.That(walk.Go(0.2f).Leader.Place, Is.EqualTo(place));
            walk.Leader.LetGo(Driver.Scene);
            Assert.That(walk.Go(0.2f).Leader.Place.Z, Is.EqualTo(0f).Within(0.2f));
        }

        private static Solid Block(float fromX, float toX, float fromZ, float toZ) =>
            MadeUpSolids.Block(new Vector3(fromX, -FAR, fromZ), new Vector3(toX, FAR, toZ));

        // A floor that goes on higher or lower from X = 100 on.
        private static MadeUpWalk BeforeAStep(float height) =>
            new MadeUpWalk(MadeUpSolids.Floor(0f), Block(100f, FAR, -10f, height));

        private static MadeUpWalk BeforeALedge(float height) =>
            new MadeUpWalk(Block(-FAR, 100f, -height - 10f, 0f), Block(-FAR, FAR, -height - 50f, -height));

        private static MadeUpWalk BeforeASlope(float angle)
        {
            float rise = System.MathF.Tan(angle * System.MathF.PI / 180f) * 1000f;
            return new MadeUpWalk(
                MadeUpSolids.Floor(0f),
                MadeUpSolids.Ramp(new Vector3(100f, -FAR, 0f), new Vector3(1100f, FAR, rise)));
        }
    }
}
