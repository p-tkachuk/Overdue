using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Dialogs;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// Where the view is to stand, and at what it looks. The leader is seen from behind, as anna is before him, so the
    /// view stands off along -X, unless something is there.
    /// </summary>
    internal sealed class TalkViewPlaceTests
    {
        private static readonly Vector3 heroMiddle = new Vector3(0f, 0f, 24f);

        [Test]
        public void ItStandsAsideWhenSomethingIsInTheWay()
        {
            // Where the first place is and those a little aside, and then on one whole side as well.
            AssertStands(180f + 45f, -45f, Pillar());
            Solid wide = MadeUpSolids.Block(new Vector3(-100f, -100f, -50f), new Vector3(-34f, 10f, 200f));
            AssertStands(180f - 45f, -45f, wide);
        }

        [Test]
        public void ALittleAsideIsTriedFirst()
        {
            // The box around the view needs 8 units to each side, and 15 degrees aside make 12.
            AssertStands(180f + 15f, -45f, HalfPillar(0f, 20f));
            AssertStands(180f - 15f, -45f, HalfPillar(-20f, 0f));
        }

        [Test]
        public void ItStandsHigherWhenAllSidesAreTaken()
        {
            // All around him up to where the first height ends. The next one leads past above.
            AssertStands(180f, -55f, MadeUpSolids.Block(new Vector3(-150f, -150f, 0f), new Vector3(-48f, 150f, 200f)),
                MadeUpSolids.Block(new Vector3(-48f, 26f, 0f), new Vector3(150f, 150f, 200f)),
                MadeUpSolids.Block(new Vector3(-48f, -150f, 0f), new Vector3(150f, -26f, 200f)));
        }

        [Test]
        public void ItStandsAsFarAsItGetsWhenNoPlaceIsFree()
        {
            // A low ceiling: the flattest of all ways goes farthest under it.
            var stage = new TalkViewStage(
                MadeUpSolids.Block(new Vector3(-900f, -900f, 52f), new Vector3(900f, 900f, 90f)));
            stage.Open("anna", "hero", new WindowView { Lift = 0 });
            stage.Go(TalkViewStage.LONG);

            // The box goes 20 units up, and is then taken 2 down again.
            stage.AssertPlace(new Vector3(-20f, 0f, 42f), within: 0.5f);
        }

        [TestCase(null, false)]
        [TestCase(1, false)]
        [TestCase(0, true)]
        public void PeopleAreInTheWayOnlyWhenItIsSaid(int? keepsClear, bool isAside)
        {
            var stage = new TalkViewStage();
            stage.Add("other", new Vector3(-45f, 0f, 20f));
            stage.Open("anna", "hero", new WindowView { KeepsClear = keepsClear });
            stage.Go(TalkViewStage.LONG).AssertPlace(TalkViewStage.From(heroMiddle, isAside ? 225f : 180f, -45f, 64f));
        }

        [Test]
        public void TheLeaderIsNeverInTheWay()
        {
            var stage = new TalkViewStage();
            stage.Hero.PutAt(new Vector3(445f, 0f, 20f), Vector3.Zero);
            stage.Open(new WindowView { From = "anna", To = "0 0 72", KeepsClear = 0 });
            stage.Go(TalkViewStage.LONG).AssertPlace(TalkViewStage.From(new Vector3(400f, 0f, 24f), 0f, -45f, 64f));
        }

        [TestCase(Matter.Solid, true)]
        [TestCase(Matter.Window, true)]
        [TestCase(Matter.CharacterFence, true)]
        [TestCase(Matter.PlayerFence, false)]
        [TestCase(Matter.Water, false)]
        public void NotEverythingIsInTheWay(Matter matter, bool isAside)
        {
            var stage = new TalkViewStage(Pillar(matter));
            stage.Open("anna", "hero");
            stage.Go(TalkViewStage.LONG).AssertPlace(TalkViewStage.From(heroMiddle, isAside ? 225f : 180f, -45f, 64f));
        }

        [Test]
        public void ADoorIsInTheWay()
        {
            var stage = new TalkViewStage();
            stage.AddBody("door", new Vector3(-65f, 0f, 0f),
                MadeUpSolids.Block(new Vector3(-31f, -10f, -50f), new Vector3(31f, 10f, 200f)));
            stage.Open("anna", "hero");
            stage.Go(TalkViewStage.LONG).AssertPlace(TalkViewStage.From(heroMiddle, 225f, -45f, 64f));
        }

        [Test]
        public void WhatHasNoBoxIsLookedFromItself()
        {
            // Even in a wall.
            var stage = new TalkViewStage(
                MadeUpSolids.Block(new Vector3(-20f, 150f, -20f), new Vector3(60f, 250f, 60f)));
            stage.Add("spot", new Vector3(0f, 200f, 10f)).Stops = Stops.Nothing;
            stage.Open("anna", "spot");
            stage.Go(TalkViewStage.LONG).AssertPlace(new Vector3(0f, 200f, 10f));
        }

        [TestCase(Stops.Nothing)]
        [TestCase(Stops.Zone)]
        public void AThingWithoutABoxIsLookedAtWhereItStands(Stops stops)
        {
            var stage = new TalkViewStage();
            stage.Add("spot", new Vector3(0f, 200f, 10f)).Stops = stops;
            stage.Open("spot", "hero");
            stage.Go(TalkViewStage.LONG).AssertLooksAt(new Vector3(0f, 200f, 10f));
        }

        [Test]
        public void ADoorIsLookedAtInItsMiddle()
        {
            var stage = new TalkViewStage();
            stage.AddBody("door", new Vector3(0f, 200f, 10f),
                MadeUpSolids.Block(new Vector3(0f, 0f, 0f), new Vector3(40f, 20f, 100f)));
            stage.Open("door", "hero");
            stage.Go(TalkViewStage.LONG).AssertLooksAt(new Vector3(20f, 210f, 60f));
        }

        [Test]
        public void WithoutEndsItGoesByTheLeader()
        {
            var stage = new TalkViewStage();
            stage.Hero.PutAt(new Vector3(100f, 0f, 0f), new Vector3(0f, 90f, 0f));
            stage.Walking.Yaw = 90f;
            stage.Open(new WindowView { To = "null", Ahead = 45 });
            Assert.That(stage.HasTheView, Is.False, "No end is left.");
            stage.Say("cam_anoxmariomode 1", "cam_set cam_fwddist 45").Go(TalkViewStage.LONG);
            stage.AssertPlace(TalkViewStage.From(new Vector3(100f, 0f, 24f), 270f, -45f, 64f));
            stage.AssertLooksAt(new Vector3(100f, 45f, 72f));
        }

        [Test]
        public void ItFollowsWhereSomebodyIsDrawn()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from hero", "cam_to anna", "cam_set cam_lagfactor 2000", "cam_set cam_movespeed 100000");
            stage.GoToTick();
            stage.Anna.MoveTo(new Vector3(400f, 100f, 0f), Vector3.Zero);
            stage.Go(2);
            stage.AssertLooksAt(new Vector3(400f, 100f * stage.Clock.Share, 72f), within: 1f);
            Assert.That(stage.Clock.Share, Is.InRange(0.2f, 0.8f));
        }

        [Test]
        public void ItFollowsOneWhomADialogMovesFromTheNextTickOn()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from hero", "cam_to anna", "cam_set cam_lagfactor 2000", "cam_set cam_movespeed 100000");
            stage.GoToTick();
            Vector3 before = stage.Anna.Place;
            stage.Anna.GlideTo(before + Vector3.UnitY * 100f, Vector3.Zero);
            stage.Go(2);
            stage.AssertLooksAt(before + new Vector3(0f, 0f, 72f), within: 1f);

            stage.GoToTick();
            stage.Go(2);
            stage.AssertLooksAt(before + new Vector3(0f, 100f * stage.Clock.Share, 72f), within: 1f);
        }

        // Whether it stands there with these in the level.
        private static void AssertStands(float yaw, float pitch, params Solid[] solids)
        {
            var stage = new TalkViewStage(solids);
            stage.Open("anna", "hero");
            stage.Go(TalkViewStage.LONG).AssertPlace(TalkViewStage.From(heroMiddle, yaw, pitch, 64f));
        }

        private static Solid Pillar(Matter matter = Matter.Solid) =>
            MadeUpSolids.Block(new Vector3(-100f, -10f, -50f), new Vector3(-34f, 10f, 200f), matter);

        // From one Y to another where the first place is.
        private static Solid HalfPillar(float right, float left) =>
            MadeUpSolids.Block(new Vector3(-100f, right, -50f), new Vector3(-45f, left, 200f));
    }
}
