using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>How the picture follows where the view is to be.</summary>
    public sealed class TrailTests
    {
        [TestCase(2f, 60, 0.578f)]
        [TestCase(2f, 30, 0.655f)]
        [TestCase(2f, 144, 0.533f)]
        [TestCase(5f, 60, 0.159f)]
        [TestCase(5f, 30, 0.223f)]
        [TestCase(5f, 144, 0.127f)]
        [TestCase(20f, 60, 0.029f)]
        [TestCase(0f, 60, 1f)]
        [TestCase(1f, 60, 1f)]
        [TestCase(0.5f, 60, 1f)]
        public void EachFrameItGoesAShareOfTheWay(float lag, int framesPerSecond, float share)
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f)) { FramesPerSecond = framesPerSecond };
            view.Settings.Choose("cam_lagfactor", lag);
            Vector3 before = view.Enter().Eye.Place;
            float left = 100f;
            view.Step(new Vector3(0f, left, 0f));
            for (int frame = 0; frame < 5; frame++)
            {
                view.Frame();
                left *= 1f - share;
                view.AssertPlace(before + new Vector3(0f, 100f - left, 0f), 0.6f);
            }
        }

        [Test]
        public void TheAnglesGoFourFifthsOfTheWayInEachFrame()
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f)) { IsLed = true };
            view.Frame().Move(-200f, 100f);
            view.AssertAngles(15f + 8f, 16f);
            view.Frame();
            view.AssertAngles(15f + 9.6f, 19.2f);
            Assert.That(view.Run.Yaw, Is.EqualTo(20f).Within(0.01f), "The walk goes by the look at once.");
        }

        [TestCase(170f, 40f)]
        [TestCase(-170f, -40f)]
        [TestCase(530f, 40f)]
        public void TheyTurnTheShorterWay(float yaw, float left)
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f)) { IsLed = true };
            view.Leader.PutAt(Vector3.Zero, new Vector3(0f, yaw, 0f));
            view.Frame().Move(-left * 10f, 0f);
            view.AssertAngles(15f, yaw + left * 0.8f);
            view.Go(10);
            view.AssertAngles(15f, yaw + left);
        }

        [Test]
        public void ItIsNeverInAWallOnItsWay()
        {
            // The view goes round the edge of a wall that stands on one side of him.
            Solid wall = MadeUpSolids.Block(new Vector3(-300f, 20f, 0f), new Vector3(-12f, 60f, 300f));
            var view = new MadeUpView(MadeUpSolids.Floor(0f), wall) { IsLed = true };
            view.Settings.Choose("cam_lagfactor", 5f);
            view.Leader.PutAt(new Vector3(0f, 30f, 0f), new Vector3(0f, 90f, 0f));
            view.Go(5).Run.Zip();
            Assert.That(view.Eye.Place.Y, Is.LessThan(-20f));
            for (int frame = 0; frame < 60; frame++)
            {
                view.Move(60f, 0f);
                Eye eye = view.Eye;
                Matter matter = view.Level.Space.At(eye.Place) & Matter.Solid;
                Assert.That(matter, Is.EqualTo(Matter.None), $"{eye.Place}, frame {frame}.");
            }
        }

        [Test]
        public void OutOfAWallItGoesToWhereTheWallIsSeenFromHim()
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f), MadeUpSolids.Block(
                new Vector3(-300f, 40f, 0f), new Vector3(300f, 60f, 300f)));
            view.Settings.Choose("cam_lagfactor", 20f);
            view.Enter();
            // He is put on the other side: on its way after him it comes into the wall.
            view.Step(new Vector3(0f, 120f, 0f));
            bool wasSeen = false;
            for (int frame = 0; frame < 200; frame++)
            {
                float before = view.Eye.Place.Y;
                view.Frame();
                Assert.That(view.Eye.Place.Y, Is.Not.InRange(40.01f, 59.99f));
                wasSeen |= before < 40f && MathF.Abs(view.Eye.Place.Y - 61f) < 0.1f;
            }

            Assert.That(wasSeen, "It comes out on his side, a unit before the wall.");
        }

        [Test]
        public void AWindowOrAFenceDoesNotBringItOut()
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f), MadeUpSolids.Block(
                new Vector3(-300f, 40f, 0f), new Vector3(300f, 90f, 300f), Matter.Window));
            view.Settings.Choose("cam_lagfactor", 20f);
            view.Enter();
            view.Step(new Vector3(0f, 200f, 0f));
            bool wasInside = false;
            for (int frame = 0; frame < 200; frame++)
            {
                wasInside |= view.Frame().Eye.Place.Y is > 45f and < 85f;
            }

            Assert.That(wasInside);
        }
    }
}
