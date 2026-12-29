using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>Which way he goes, and which way he faces.</summary>
    public sealed class WayTests
    {
        [TestCase("forward", 0f)]
        [TestCase("back", 180f)]
        [TestCase("moveleft", 90f)]
        [TestCase("moveright", -90f)]
        [TestCase("forward moveleft", 45f)]
        [TestCase("forward moveright", -45f)]
        [TestCase("back moveleft", 135f)]
        [TestCase("back moveright", -135f)]
        [TestCase("forward back", 0f)]
        [TestCase("forward back moveleft", 0f)]
        [TestCase("forward moveleft moveright", 0f)]
        [TestCase("back moveleft moveright", 0f)]
        [TestCase("forward back moveleft moveright", 0f)]
        public void TheKeysTurnHimFromTheWayThePlayerLooks(string held, float turn)
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Yaw = 30f;
            walk.Hold(held.Split(' ')).Go(1f);
            Assert.That(Off(WayOf(walk.Leader.Velocity), 30f + turn), Is.LessThan(1f), "He goes that way.");
            Assert.That(Off(walk.Leader.Angles.Y, 30f + turn), Is.LessThan(1f), "He faces that way.");
            Assert.That(walk.Run.IsLed, Is.True);
        }

        [Test]
        public void BothSideKeysAreAsNone()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Hold(MadeUpWalk.LEFT, MadeUpWalk.RIGHT);
            Assert.That(walk.Pace(), Is.LessThan(0.1f));
        }

        [Test]
        public void HeGoesAtOnceAndTurnsAMomentLater()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Hold(MadeUpWalk.LEFT).Frame();
            Assert.That(Off(WayOf(walk.Leader.Velocity), 90f), Is.LessThan(1f), "He goes to the left.");
            Assert.That(Off(walk.Leader.Angles.Y, 0f), Is.LessThan(25f), "He has hardly turned.");
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(200)]
        public void HeTurnsFastAtFirstAndThenSlower(int framesPerSecond)
        {
            MadeUpWalk walk = OnOpenGround();
            walk.FramesPerSecond = framesPerSecond;
            walk.Hold(MadeUpWalk.LEFT);
            float half = walk.GoUntil(() => walk.Leader.Angles.Y > 45f);
            float most = half + walk.GoUntil(() => walk.Leader.Angles.Y > 81f);
            Assert.That(half, Is.EqualTo(0.07f).Within(0.035f));
            Assert.That(most, Is.EqualTo(0.215f).Within(0.035f));
        }

        [Test]
        public void HeTurnsTheShorterWay()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Hold(MadeUpWalk.BACK, MadeUpWalk.LEFT).Go(1f);
            walk.Hold(MadeUpWalk.BACK, MadeUpWalk.RIGHT);
            for (int frame = 0; frame < 30; frame++)
            {
                walk.Frame();
                Assert.That(Off(walk.Leader.Angles.Y, 180f), Is.LessThan(46f), "By his back.");
            }

            Assert.That(Off(walk.Leader.Angles.Y, -135f), Is.LessThan(2f));
        }

        [Test]
        public void WhileHeGoesHeTurnsWithTheViewAtOnce()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            walk.Yaw = 70f;
            Assert.That(Off(walk.Frame().Leader.Angles.Y, 70f), Is.LessThan(0.1f));
        }

        [Test]
        public void WhileHeStandsTheViewTurnsWithoutHim()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Hold(MadeUpWalk.LEFT).Go(1f);
            walk.Hold();
            walk.Yaw = 200f;
            Assert.That(Off(walk.Go(1f).Leader.Angles.Y, 90f), Is.LessThan(1f));
            Assert.That(walk.Run.IsLed, Is.False);
        }

        [Test]
        public void HeFacesAsHeIsPutUntilAKeyIsHeld()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Leader.PutAt(walk.Leader.Place, new Vector3(0f, 250f, 0f));
            walk.Yaw = 10f;
            Assert.That(Off(walk.Go(0.5f).Leader.Angles.Y, 250f), Is.LessThan(0.1f));
            Assert.That(Off(walk.Hold(MadeUpWalk.FORWARD).Go(1f).Leader.Angles.Y, 10f), Is.LessThan(0.1f));
        }

        [Test]
        public void HeStaysUpright()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Hold(MadeUpWalk.FORWARD, MadeUpWalk.LEFT).Go(1f);
            Assert.That(new[] { walk.Leader.Angles.X, walk.Leader.Angles.Z }.All(angle => angle == 0f), Is.True);
        }

        private static MadeUpWalk OnOpenGround() => new MadeUpWalk(MadeUpSolids.Floor(0f));

        private static float WayOf(Vector3 velocity) => MathF.Atan2(velocity.Y, velocity.X) * 180f / MathF.PI;

        private static float Off(float angle, float expected) => MathF.Abs(MathF.IEEERemainder(angle - expected, 360f));
    }
}
