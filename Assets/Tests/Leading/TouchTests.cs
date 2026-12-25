using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>What he touches, what he stands on, and what carries him.</summary>
    public sealed class TouchTests
    {
        [Test]
        public void HeTouchesTheZonesHeIsInInEveryFrame()
        {
            MadeUpWalk walk = OnOpenGround();
            Entity here = walk.AddZone(new Vector3(-50f, -50f, 0f), new Vector3(50f, 50f, 50f));
            walk.AddZone(new Vector3(100f, -50f, 0f), new Vector3(150f, 50f, 50f));
            Entity large = walk.AddZone(new Vector3(-500f, -500f, 0f), new Vector3(500f, 500f, 50f));
            for (int frame = 0; frame < 3; frame++)
            {
                Assert.That(walk.Frame().Movers.Touched, Is.EqualTo(new[] { here, large }));
            }

            Assert.That(walk.Movers.LastMover, Is.SameAs(walk.Leader));
            Assert.That(walk.Run.Met, Is.Empty, "He has run into nothing.");
        }

        [Test]
        public void HeTouchesAZoneThatLiesFlushBehindAWall()
        {
            MadeUpWalk walk = Before(MadeUpSolids.Block(new Vector3(100f, -500f, 0f), new Vector3(101f, 500f, 200f)));
            Entity behind = walk.AddZone(new Vector3(100.5f, -50f, 0f), new Vector3(150f, 50f, 50f));
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.Movers.Touched, Is.EqualTo(new[] { behind }));
            walk.Hold(MadeUpWalk.BACK).Go(0.2f);
            Assert.That(walk.Movers.Touched, Is.Empty);
        }

        [Test]
        public void HeTouchesWhatHeRunsInto()
        {
            MadeUpWalk walk = OnOpenGround();
            Entity zone = walk.AddZone(new Vector3(-500f, -500f, 0f), new Vector3(500f, 500f, 50f));
            Entity door = walk.AddBody(
                Vector3.Zero, MadeUpSolids.Block(new Vector3(100f, -500f, 0f), new Vector3(116f, 500f, 200f)));
            walk.Hold(MadeUpWalk.FORWARD).Go(0.2f);
            Assert.That(walk.Movers.Touched, Has.No.Member(door), "He is not there yet.");

            walk.Go(1f);
            Assert.That(walk.Movers.Touched, Is.EqualTo(new[] { zone, door }), "Once each, and the zones first.");
            Assert.That(walk.Run.Met, Is.EqualTo(new[] { door }));

            walk.Hold().Go(0.5f);
            Assert.That(walk.Movers.Touched, Is.EqualTo(new[] { zone }), "He only stands beside it.");
        }

        [Test]
        public void HeMeetsWhomHeRunsInto()
        {
            MadeUpWalk walk = OnOpenGround();
            Entity somebody = walk.AddSomebody(new Vector3(100f, 0f, 0f));
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.Run.Met, Is.EqualTo(new[] { somebody }));
            Assert.That(walk.Movers.Touched, Is.EqualTo(new[] { somebody }));
        }

        [Test]
        public void HeTouchesWhatHeStandsOn()
        {
            MadeUpWalk walk = OnOpenGround();
            Entity lift = AddLift(walk);
            walk.At(0f, 200f, 10.05f).Go(0.2f);
            Assert.That(walk.Ground, Is.SameAs(lift));
            Assert.That(walk.IsOnGround, Is.True);
            Assert.That(walk.Movers.Touched, Is.EqualTo(new[] { lift }));

            walk.At(0f, 0f).Go(0.2f);
            Assert.That(walk.Ground, Is.Null);
            Assert.That(walk.IsOnGround, Is.True);
        }

        [Test]
        public void ZonesAreTouchedAlsoWhileASceneMovesHim()
        {
            MadeUpWalk walk = OnOpenGround();
            Entity zone = walk.AddZone(new Vector3(300f, -50f, 0f), new Vector3(350f, 50f, 50f));
            walk.Leader.Take(Driver.Scene);
            walk.Leader.PutAt(new Vector3(320f, 0f, 30f), Vector3.Zero);
            Assert.That(walk.Frame().Movers.Touched, Is.EqualTo(new[] { zone }));
        }

        [Test]
        public void WhoeverIsTouchedMayMoveHimAway()
        {
            MadeUpWalk walk = OnOpenGround();
            var there = new Vector3(0f, 1000f, 0.05f);
            walk.AddZone(new Vector3(50f, -50f, 0f), new Vector3(90f, 50f, 50f));
            walk.AddZone(new Vector3(50f, -50f, 0f), new Vector3(90f, 50f, 50f));
            walk.Movers.WhenTouched = zone => walk.Leader.PutAt(there, Vector3.Zero);
            walk.Hold(MadeUpWalk.FORWARD);
            walk.GoUntil(() => walk.Leader.Place.Y > 500f);
            Assert.That(walk.Leader.Place, Is.EqualTo(there));
            walk.Movers.WhenTouched = zone => walk.Level.Remove(zone);
            Assert.That(() => walk.At(60f, 0f).Go(0.2f), Throws.Nothing);
        }

        [Test]
        public void HeIsDrawnGoingWithTheLiftThatCarriesHim()
        {
            MadeUpWalk walk = OnOpenGround();
            Entity lift = AddLift(walk);
            walk.At(0f, 200f, 10.05f).Go(0.2f);
            walk.Tick = () =>
            {
                lift.MoveTo(lift.Place + new Vector3(0f, 0f, 8f), Vector3.Zero);
                walk.Leader.MoveTo(walk.Leader.Place + new Vector3(0f, 0f, 8f), walk.Leader.Angles);
            };
            walk.Hold(MadeUpWalk.FORWARD, MadeUpWalk.SLOWLY);
            for (int frame = 0; frame < 60; frame++)
            {
                float before = walk.Leader.Place.X;
                walk.Frame();
                Vector3 drawn = Vector3.Lerp(walk.Leader.PlaceBefore, walk.Leader.Place, walk.Clock.Share);
                float top = Vector3.Lerp(lift.PlaceBefore, lift.Place, walk.Clock.Share).Z + 10f;
                Assert.That(drawn.Z, Is.EqualTo(top).Within(0.3f), "He is drawn on the lift.");
                Assert.That(drawn.X, Is.EqualTo(walk.Leader.Place.X).Within(0.01f), "His own way is drawn at once.");
                Assert.That(walk.Leader.Place.X, Is.GreaterThanOrEqualTo(before));
                Assert.That(walk.Ground, Is.SameAs(lift));
            }
        }

        [Test]
        public void HeIsDrawnTurningWithWhatTurnsHim()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Go(0.1f);
            walk.Tick = () => walk.Leader.MoveTo(walk.Leader.Place, walk.Leader.Angles + new Vector3(0f, 9f, 0f));
            for (int frame = 0; frame < 30; frame++)
            {
                walk.Frame();
            }

            float now = walk.Leader.Angles.Y;
            Assert.That(now, Is.GreaterThan(30f), "He keeps the turn.");
            Assert.That(walk.Leader.AnglesBefore.Y, Is.EqualTo(now - 9f).Within(0.01f));
        }

        [Test]
        public void HeWalksOutOfADoorThatShutsOnHim()
        {
            MadeUpWalk walk = OnOpenGround();
            Entity door = walk.AddBody(
                new Vector3(0f, 0f, 120f), MadeUpSolids.Block(new Vector3(-8f, -80f, 0f), new Vector3(8f, 80f, 120f)));
            walk.Go(0.2f);
            walk.Tick = () =>
                door.MoveTo(Vector3.Max(door.Place - new Vector3(0f, 0f, 10f), Vector3.Zero), Vector3.Zero);
            walk.Go(1.5f);
            Assert.That(walk.IsFree, Is.False, "It has shut on him.");
            Assert.That(walk.Leader.Place.X, Is.EqualTo(0f).Within(0.2f), "Nobody pushes him.");

            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.IsFree, Is.True);
            Assert.That(walk.Leader.Place.X, Is.GreaterThan(8f + MadeUpWalk.HALF_WIDTH));
        }

        [Test]
        public void HeFollowsALiftThatGoesDown()
        {
            MadeUpWalk walk = OnOpenGround();
            Entity lift = AddLift(walk);
            lift.PutAt(new Vector3(0f, 0f, 200f), Vector3.Zero);
            walk.At(0f, 200f, 210.05f).Go(0.2f);
            walk.Tick = () => lift.MoveTo(lift.Place - new Vector3(0f, 0f, 10f), Vector3.Zero);
            for (int frame = 0; frame < 60; frame++)
            {
                Assert.That(walk.Frame().Leader.Place.Z, Is.EqualTo(lift.Place.Z + 10f).Within(10.3f));
            }
        }

        private static MadeUpWalk OnOpenGround() => new MadeUpWalk(MadeUpSolids.Floor(0f));

        private static MadeUpWalk Before(Solid wall) => new MadeUpWalk(MadeUpSolids.Floor(0f), wall);

        private static Entity AddLift(MadeUpWalk walk) => walk.AddBody(
            Vector3.Zero, MadeUpSolids.Block(new Vector3(-300f, 100f, 0f), new Vector3(300f, 300f, 10f)));
    }
}
