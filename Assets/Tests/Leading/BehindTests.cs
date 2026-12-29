using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>Where he is seen from, from behind, and what is in the way of that.</summary>
    public sealed class BehindTests
    {
        private static readonly Solid FLOOR = MadeUpSolids.Floor(0f);

        [Test]
        public void ALevelBeginsBehindHimAndAQuarterDown()
        {
            var view = new MadeUpView(FLOOR);
            view.Leader.PutAt(new Vector3(10f, 20f, 0f), new Vector3(0f, 120f, 0f));
            view.Enter();
            view.AssertPlace(MadeUpView.Behind(view.Leader.Place, 15f, 120f));
            view.AssertAngles(15f, 120f);
            Assert.That(view.Eye.FieldOfView, Is.EqualTo(90f));
            Assert.That(view.Run.Yaw, Is.EqualTo(120f));

            view.Go(5);
            view.AssertPlace(MadeUpView.Behind(view.Leader.Place, 15f, 120f));
        }

        [TestCase(30f, 200f)]
        [TestCase(110f, 20f)]
        public void HeightAndDistanceAreTheVariables(float lift, float distance)
        {
            var view = new MadeUpView(FLOOR);
            view.Settings.Choose("cam_lift", lift);
            view.Settings.Choose("cam_fardist", distance);
            view.Frame();
            view.AssertPlace(MadeUpView.Behind(Vector3.Zero, 15f, 0f, lift, distance));
        }

        [Test]
        public void ItCanLookAtAPointBeforeHimFromAsMuchFurtherBack()
        {
            var view = new MadeUpView(FLOOR);
            view.Leader.PutAt(Vector3.Zero, new Vector3(0f, 90f, 0f));
            view.Settings.Choose("cam_fwddist", 40f);
            view.Frame();
            view.AssertPlace(MadeUpView.Behind(new Vector3(0f, 40f, 0f), 15f, 90f, distance: 104f));
        }

        // The point goes on level as a cube 32 units wide. The view is 104 units behind it, 15 degrees up.
        [TestCase(50f, 34f, TestName = "AWallBeforeHimStopsThePoint")]
        [TestCase(15f, 0f, TestName = "WhoIsTooNearToAWallIsLookedAtHimself")]
        public void WhatIsBeforeHimKeepsThePointOffIt(float wall, float expected)
        {
            Solid solid = MadeUpSolids.Block(new Vector3(wall, -300f, 0f), new Vector3(wall + 50f, 300f, 300f));
            var view = new MadeUpView(FLOOR, solid);
            view.Settings.Choose("cam_fwddist", 40f);
            view.Frame();
            view.AssertPlace(MadeUpView.Behind(new Vector3(expected, 0f, 0f), 15f, 0f, distance: 104f), 0.2f);
        }

        [Test]
        public void ALineCanLowerTheViewUntilHeWalksOrStopsAgain()
        {
            var view = new MadeUpView(FLOOR);
            view.Enter().Settings.Set("cam_lift", 16f);
            view.Go(60);
            view.AssertPlace(MadeUpView.Behind(Vector3.Zero, 15f, 0f, 16f));
            view.IsLed = true;
            view.Go(60);
            view.AssertPlace(MadeUpView.Behind(Vector3.Zero, 15f, 0f));
        }

        [TestCase("character_pal", 42f)]
        [TestCase("Character_Paco", 92f)]
        [TestCase("character_somebody", 60f)]
        public void TwoHaveAHeightOfTheirOwn(string kind, float lift)
        {
            var view = new MadeUpView(FLOOR);
            view.Leader.Kind = new EntityKind(kind, Nature.Character);
            view.Settings.Choose("cam_lift", 60f);
            view.Frame();
            view.AssertPlace(MadeUpView.Behind(Vector3.Zero, 15f, 0f, lift));
        }

        [TestCase(Matter.Solid, true)]
        [TestCase(Matter.Window, true)]
        [TestCase(Matter.CharacterFence, true)]
        [TestCase(Matter.PlayerFence, false)]
        [TestCase(Matter.Water, false)]
        [TestCase(Matter.Mist, false)]
        public void AWallBehindHimBringsTheViewNearer(Matter matter, bool isInTheWay)
        {
            Solid wall = MadeUpSolids.Block(new Vector3(-100f, -300f, 0f), new Vector3(-40f, 300f, 300f), matter);
            var view = new MadeUpView(FLOOR, wall);
            view.Frame();
            Vector3 free = MadeUpView.Behind(Vector3.Zero, 15f, 0f);
            // The cube around the view, 16 units wide, touches the wall.
            view.AssertPlace(isInTheWay
                ? new Vector3(0f, 0f, 72f) + (free - new Vector3(0f, 0f, 72f)) * (32f / -free.X)
                : free);
        }

        [Test]
        public void ADoorIsInTheWayAndPeopleAreNot()
        {
            var view = new MadeUpView(FLOOR);
            view.AddSomebody(new Vector3(-40f, 0f, 0f)).Highest = new Vector3(12f, 12f, 200f);
            Solid leaf = MadeUpSolids.Block(new Vector3(0f, -50f, 0f), new Vector3(8f, 50f, 128f));
            Entity door = view.AddBody(new Vector3(-60f, 0f, -300f), leaf);
            view.Frame();
            view.AssertPlace(MadeUpView.Behind(Vector3.Zero, 15f, 0f));

            door.PutAt(new Vector3(-60f, 0f, 0f), Vector3.Zero);
            view.Go(60);
            Assert.That(view.Eye.Place.X, Is.EqualTo(-44f).Within(0.1f));

            door.PutAt(new Vector3(-60f, 0f, -300f), Vector3.Zero);
            view.Go(60);
            view.AssertPlace(MadeUpView.Behind(Vector3.Zero, 15f, 0f), 0.2f);
        }

        [Test]
        public void ALowCeilingLowersIt()
        {
            Solid ceiling = MadeUpSolids.Block(new Vector3(-300f, -300f, 70f), new Vector3(300f, 300f, 90f));
            var view = new MadeUpView(FLOOR, ceiling);
            view.Settings.Choose("cam_fardist", 0f);
            view.Frame();
            view.AssertPlace(new Vector3(0f, 0f, 60.5f));
        }

        [Test]
        public void WhatHeStandsInDoesNotHoldTheView()
        {
            var view = new MadeUpView(FLOOR);
            view.AddBody(Vector3.Zero, MadeUpSolids.Block(new Vector3(-6f, -6f, 0f), new Vector3(6f, 6f, 40f)));
            view.Frame();
            view.AssertPlace(MadeUpView.Behind(Vector3.Zero, 15f, 0f));
        }

        [Test]
        public void ItGoesWithHimAsHeIsDrawnOnALift()
        {
            var view = new MadeUpView(FLOOR) { FramesPerSecond = 40 };
            view.Settings.Choose("cam_lagfactor", 0f);
            view.Go(20);
            var heights = new List<float>();
            for (int frame = 0; frame < 40; frame++)
            {
                if (view.Frame().Clock.IsTick)
                {
                    // It moves between this frame and the next, which is all the same to the view.
                    view.Leader.MoveTo(view.Leader.Place + new Vector3(0f, 0f, 10f), Vector3.Zero);
                }

                heights.Add(view.Eye.Place.Z);
            }

            for (int frame = 8; frame < heights.Count; frame++)
            {
                Assert.That(heights[frame] - heights[frame - 1], Is.EqualTo(2.5f).Within(0.1f), $"Frame {frame}.");
            }
        }

        [Test]
        public void WithNobodyLeadingNothingHappens()
        {
            var view = new MadeUpView(FLOOR);
            Entity leader = view.Leader;
            view.Level.Leader = null;
            view.Go(3);
            view.Run.Center();
            view.Run.Zip();
            Assert.That(view.Run.Near, Is.Empty);

            leader.PutAt(new Vector3(500f, 0f, 0f), new Vector3(0f, 90f, 0f));
            view.Level.Leader = leader;
            view.Frame();
            view.AssertPlace(MadeUpView.Behind(leader.Place, 15f, 90f));
        }
    }
}
