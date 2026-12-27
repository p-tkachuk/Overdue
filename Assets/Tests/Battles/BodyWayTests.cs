using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Where those who fight are sent, and how they face there.</summary>
    internal sealed class BodyWayTests
    {
        [TestCase("rat norotate novanish")]
        [TestCase("rat friend")]
        public void AnEnemyWalksToHisSpotHoweverFarItIsAndSoDoesAFriend(string record)
        {
            BodyStage stage = With(new Vector3(2000f, 0f, -300f), 45f);
            Fighter who = stage.Bring(stage.Other(record, stage.Spot(1)));
            who.Body.Animation.Ask(new Act("roar_a", ActKind.Loop));
            bool isThere = false;

            stage.Stage.Arrive(who, () => isThere = true);

            HoldErrand(who, stage.Spot(1).Place, 45f, false);
            Assert.AreEqual(new[] { $"send {who.Body.Number}" }, stage.Walks.Asked);
            Assert.IsFalse(stage.Walks.WasSentForLater);
            Assert.IsFalse(isThere);
            Assert.IsTrue(who.Body.Animation.IsAsked);
        }

        [TestCase(256f, 0f, 0f, false)]
        [TestCase(257f, 0f, 0f, true)]
        [TestCase(200f, 150f, 60f, true, Description = "The height counts: 250 units over the ground, 257 in all.")]
        [TestCase(0f, 0f, -16f, false)]
        [TestCase(0f, 0f, -17f, true, Description = "He stands too high above it.")]
        [TestCase(0f, 0f, 200f, false)]
        public void ThePartyRunsUnlessItIsFar(float x, float y, float z, bool isFar)
        {
            BodyStage stage = With(new Vector3(x, y, z), 45f);
            stage.Ground.Floor = z - 10f;
            Fighter who = stage.Bring(stage.Member("Vex", stage.Spot(1)));
            stage.Level.Ticks++;
            Vector3? whenThere = null;

            stage.Stage.Arrive(who, () => whenThere = who.Body.Place);

            if (isFar)
            {
                var landed = new Vector3(x, y, z - 10f + 0.03125f);
                Assert.AreEqual(landed, whenThere, "He is there before anybody hears of it.");
                Assert.AreEqual(landed, who.Body.PlaceBefore, "Nobody sees him go there.");
                Assert.AreEqual(45f, who.Body.Angles.Y);
                Assert.IsEmpty(stage.Walks.Asked);
            }
            else
            {
                Assert.IsNull(whenThere);
                HoldErrand(who, stage.Spot(1).Place, 45f, true);
            }
        }

        [Test]
        public void WhatACompanionPlaysAsTheBattleBeginsGoesOnWhileHeRuns()
        {
            BodyStage stage = With(new Vector3(50f, 0f, 0f));
            Fighter who = stage.Bring(stage.Member("Oona", stage.Spot(1)));
            stage.Battle.Phase = Phase.Arriving;
            who.Body.Animation.Ask(new Act("wave_a", ActKind.Loop));

            stage.Stage.Arrive(who, () => { });

            Assert.IsTrue(who.Body.Animation.IsAsked);
        }

        [Test]
        public void WhoComesInForAnotherAlwaysRuns()
        {
            BodyStage stage = With(new Vector3(50f, 0f, 0f), 45f);
            stage.Bring(stage.Other("rat"));
            stage.Battle.Phase = Phase.Fighting;
            Fighter who = stage.Bring(stage.Member("Tully", stage.Spot(1)));
            who.Body.Animation.Ask(new Act("sit_a", ActKind.Loop));

            stage.Stage.Arrive(who, () => { });

            HoldErrand(who, stage.Spot(1).Place, 45f, true);
            Assert.IsFalse(who.Body.Animation.IsAsked);
        }

        [Test]
        public void WhoCannotMoveIsThere()
        {
            BodyStage stage = With(new Vector3(500f, 0f, 0f), 45f);
            Fighter who = stage.Bring(stage.Other("tree nomove", stage.Spot(1)));
            int there = 0;

            stage.Stage.Arrive(who, () => there++);

            Assert.AreEqual(1, there);
            Assert.AreEqual((new Vector3(100f, 0f, 0f), Vector3.Zero), (who.Body.Place, who.Body.Angles));
            Assert.IsEmpty(stage.Walks.Asked);
        }

        [Test]
        public void ButHeTakesAStepWhenHeIsToldTo()
        {
            BodyStage stage = With(new Vector3(500f, 0f, 0f));
            Fighter who = stage.Bring(stage.Other("tree nomove", stage.Spot(1)));

            stage.Stage.Step(who, () => { });

            HoldErrand(who, stage.Spot(1).Place, 0f, false);
        }

        [Test]
        public void InAStepEverybodyTurnsToThoseHeFights()
        {
            BodyStage stage = With(new Vector3(1000f, 1000f, 0f), 45f);
            Fighter rat = stage.Bring(stage.Other("rat"));
            Fighter dead = stage.Bring(stage.Other("dog", null, 0f)), absent = stage.Other("cat");
            Fighter vex = stage.Bring(stage.Member("Vex")), oona = stage.Bring(stage.Member("Oona"));
            rat.Body.PutAt(new Vector3(1000f, 1400f, 0f), Vector3.Zero);
            dead.Body.PutAt(new Vector3(600f, 1000f, 500f), Vector3.Zero);
            vex.Body.PutAt(new Vector3(1000f, 1100f, 0f), Vector3.Zero);
            oona.Body.PutAt(new Vector3(1400f, 1000f, 0f), Vector3.Zero);
            vex.Spot = rat.Spot = stage.Spot(1);
            rat.Body.Animation.Ask(new Act("roar_a", ActKind.Loop));

            stage.Stage.Step(vex, () => { });
            stage.Stage.Step(rat, () => { });

            // Vex: half to the rat (0, 200), from there half to the dead dog (-200, 100).
            HoldErrand(vex, stage.Spot(1).Place, 153.43495f, true);

            // The rat: half to Vex (0, 50), from there half to Oona (200, 25).
            HoldErrand(rat, stage.Spot(1).Place, 7.125016f, false);
            Assert.IsFalse(rat.Body.Animation.IsAsked);
            Assert.IsNull(absent.Body);
        }

        [TestCase("rat", 45f)]
        [TestCase("rat friend", 45f, Description = "Only the party looks at the others.")]
        [TestCase("rat norotate", 120f)]
        public void WithNobodyToLookAtTheSpotSaysHow(string record, float yaw)
        {
            BodyStage stage = With(new Vector3(200f, 0f, 0f), 45f);
            Fighter who = stage.Bring(stage.Other(record, stage.Spot(1)));
            who.Body.PutAt(who.Body.Place, new Vector3(0f, 120f, 0f));
            stage.Bring(stage.Other("dog"));

            stage.Stage.Step(who, () => { });

            HoldErrand(who, stage.Spot(1).Place, yaw, false);
        }

        [Test]
        public void WhoIsNotToBeTurnedKeepsHisWay()
        {
            BodyStage stage = With(new Vector3(200f, 0f, 0f), 45f);
            stage.Bring(stage.Member("Vex"));
            Fighter who = stage.Bring(stage.Other("rat norotate", stage.Spot(1)));
            who.Body.PutAt(who.Body.Place, new Vector3(0f, 120f, 0f));

            stage.Stage.Step(who, () => { });

            HoldErrand(who, stage.Spot(1).Place, 120f, false);
        }

        [Test]
        public void NobodyWaitsForOneWhoIsNotThereOrHasNoSpot()
        {
            BodyStage stage = With(Vector3.Zero);
            Fighter absent = stage.Other("rat", stage.Spot(1)), homeless = stage.Bring(stage.Other("dog"));
            int there = 0;

            stage.Stage.Arrive(absent, () => there++);
            stage.Stage.Step(absent, () => there++);
            stage.Stage.Arrive(homeless, () => there++);
            stage.Stage.Step(homeless, () => there++);
            stage.Stage.Arm(absent);
            stage.Stage.GoBack(homeless);
            stage.Stage.GoBack(absent);
            stage.Stage.Settle(new[] { absent, homeless });
            stage.Stage.Raise(absent);
            stage.Stage.Remove(absent);

            Assert.AreEqual(4, there);
            Assert.IsFalse(stage.Stage.LeaveDead(absent));
            Assert.AreEqual(new Vector3(100f, 0f, 0f), homeless.Body.Place);
            Assert.IsEmpty(stage.Walks.Asked);
            Assert.IsEmpty(stage.Log);
        }

        private static BodyStage With(Vector3 spot, float yaw = 0f)
        {
            var stage = new BodyStage();
            stage.AddSpot(1, spot, yaw);
            return stage;
        }

        private static void HoldErrand(Fighter who, Vector3 place, float yaw, bool isRunning)
        {
            Errand errand = who.Body.Walk?.Errand;
            Assert.IsNotNull(errand, "Nobody has sent him.");
            Assert.AreEqual(place, errand.Place);
            Assert.AreEqual(yaw, errand.Yaw ?? float.NaN, 0.001f);
            Assert.AreEqual(isRunning, errand.IsRunning);
            Assert.AreEqual((16f, true, true), (errand.Reach, errand.IsExact, errand.IsStraight));
            Assert.IsNull(errand.After);
            Assert.IsFalse(errand.IsThere);
        }
    }
}
