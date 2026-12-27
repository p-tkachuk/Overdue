using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Who lies there dead, who goes, and what the level is like after a battle.</summary>
    internal sealed class BodyLeaveTests
    {
        private static readonly Vector3 PLACE = new Vector3(20f, 30f, 7f);

        [TestCase("rat", false)]
        [TestCase("rat friend", false)]
        [TestCase("king novanish", true)]
        public void SomeOfTheDeadStay(string record, bool stays)
        {
            var stage = new BodyStage();
            Fighter who = stage.Bring(stage.Other(record, null, 0f));

            Assert.AreEqual(stays, stage.Stage.LeaveDead(who));
            Assert.AreEqual(stays, stage.Has(who.Body));
            Assert.IsNotNull(who.Body);
            if (stays)
            {
                Assert.AreEqual((Stops.Nothing, Driver.Battle), (who.Body.Stops, who.Body.Driver));
            }
        }

        [Test]
        public void TheDeadOfThePartyLieThereUntilTheyAreRaised()
        {
            var stage = new BodyStage();
            Fighter who = stage.Bring(stage.Member("Vex", null, 0f));
            who.Body.Animation.Ask(new Act("die_a", ActKind.Hold));

            Assert.IsTrue(stage.Stage.LeaveDead(who));
            Assert.AreEqual(Stops.Nothing, who.Body.Stops);
            Assert.IsTrue(who.Body.Animation.IsAsked);

            stage.Stage.Raise(who);
            Assert.AreEqual(Stops.Box, who.Body.Stops);
            Assert.IsTrue(who.Body.Animation.IsAsked);
        }

        [Test]
        public void WhoIsTakenOutIsNotOnHisWayAnyMore()
        {
            var stage = new BodyStage();
            stage.AddSpot(1, new Vector3(50f, 0f, 0f));
            Fighter rat = stage.Bring(stage.Other("rat", stage.Spot(1)));
            Fighter vex = stage.Bring(stage.Member("Vex", stage.Spot(1)));
            int there = 0;
            stage.Stage.Step(rat, () => there++);
            stage.Stage.Step(vex, () => there++);

            stage.Stage.LeaveDead(rat);
            stage.Stage.Remove(vex);

            Assert.AreEqual("", stage.Walks.TickOf(stage.Stage.Tick));
            Assert.AreEqual(0, there);
            CollectionAssert.Contains(stage.Walks.Asked, $"stop {vex.Body.Number}");
        }

        [TestCase("rat")]
        [TestCase("king novanish")]
        public void AnyEnemyWhoLeavesIsGone(string record)
        {
            var stage = new BodyStage();
            Fighter who = stage.Bring(stage.Other(record));
            stage.Stage.Remove(who);
            Assert.IsFalse(stage.Has(who.Body));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OneOfThePartyIsAsBeforeWhenHeLeavesAndAtTheEnd(bool isEnd)
        {
            var stage = new BodyStage();
            Fighter who = stage.Bring(stage.Member("Vex", null, 0f, "weapon item_axe"));
            who.Body.Look.Model = "vex_in_a_hat.mda";
            stage.Stage.Arm(who);
            Entity axe = stage.OfClass("item_axe");
            who.Body.PutAt(PLACE, new Vector3(0f, 30f, 0f));
            who.Body.Look.Scale = new Vector3(1f, 2f, 1f);
            who.Body.Animation.Ask(new Act("die_a", ActKind.Hold));
            stage.Stage.LeaveDead(who);
            stage.Walks.Asked.Clear();

            if (isEnd)
            {
                stage.Stage.End();
            }
            else
            {
                stage.Stage.Remove(who);
            }

            Assert.IsFalse(stage.Has(axe));
            Assert.IsTrue(stage.Has(who.Body));
            Assert.AreSame(stage.Vex, stage.Level.Leader);
            Assert.AreEqual("vex_in_a_hat.mda", who.Body.Look.Model);
            Assert.AreEqual(Vector3.One, who.Body.Look.Scale);
            Assert.AreEqual((PLACE, 30f), (who.Body.Place, who.Body.Angles.Y));
            Assert.AreEqual((Stops.Box, Driver.Nobody), (who.Body.Stops, who.Body.Driver));
            Assert.IsFalse(who.Body.Animation.IsAsked);
            Assert.AreEqual(new[] { $"stop {who.Body.Number}" }, stage.Walks.Asked);
        }

        [Test]
        public void OneWhoWasNeverArmedKeepsWhatHeWears()
        {
            var stage = new BodyStage();
            Fighter who = stage.Bring(stage.Member("Vex"));
            who.Body.Look.Model = "vex_in_a_hat.mda";
            stage.Stage.Remove(who);
            Assert.AreEqual("vex_in_a_hat.mda", who.Body.Look.Model);
        }

        [Test]
        public void AtTheEndOnlyThoseStayWhoseRecordsSaySo()
        {
            var stage = new BodyStage();
            stage.AddSpot(1, PLACE);
            stage.AddSpot(2, PLACE);
            Entity stranger = stage.AddToLevel("monster_rat", PLACE);
            Entity left = stage.AddToLevel("character_ox", PLACE);
            Fighter rat = stage.Bring(stage.Other("rat")), king = stage.Bring(stage.Other("king novanish"));
            Fighter ox = stage.Bring(stage.Member("ox")), friend = stage.Bring(stage.Other("dog friend"));
            stage.Other("cat");
            stage.Stage.Remove(ox);
            stage.Battle.Fighters.Remove(ox);
            stage.Stage.LeaveDead(king);
            king.Body.Look.Offset = new Vector3(5f, 0f, 0f);
            Vector3 place = king.Body.Place;

            stage.Stage.End();

            Assert.IsFalse(stage.Has(rat.Body) || stage.Has(friend.Body));
            Assert.IsTrue(stage.Has(king.Body));
            Assert.AreEqual((Stops.Nothing, Driver.Nobody), (king.Body.Stops, king.Body.Driver));
            Assert.AreEqual((place, new Vector3(5f, 0f, 0f)), (king.Body.Place, king.Body.Look.Offset));
            CollectionAssert.Contains(stage.Walks.Asked, $"stop {king.Body.Number}");
            Assert.IsFalse(stage.Battle.Spots.Any(spot => stage.Has(spot.Entity)));
            Assert.IsTrue(stage.Has(stranger) && stage.Has(left));
            Assert.AreEqual(4, stage.Battle.Fighters.Count);
        }

        [Test]
        public void WhoWasDrawnBesideHisPlaceStandsThereInTheEnd()
        {
            var stage = new BodyStage();
            Fighter tree = stage.Bring(stage.Other("tree nomove novanish"));
            Vector3 place = tree.Body.Place;
            tree.Body.Look.Offset = new Vector3(5f, 6f, 7f);
            stage.Level.Ticks++;

            stage.Stage.End();

            Assert.AreEqual(place + new Vector3(5f, 6f, 7f), tree.Body.Place);
            Assert.AreEqual(tree.Body.Place, tree.Body.PlaceBefore, "He is not seen to go there.");
            Assert.AreEqual(Vector3.Zero, tree.Body.Look.Offset);
        }

        [Test]
        public void NothingGoesOnAfterTheEnd()
        {
            var stage = new BodyStage();
            stage.AddSpot(1, new Vector3(50f, 0f, 0f));
            Fighter king = stage.Bring(stage.Other("king novanish", stage.Spot(1)));
            int there = 0;
            stage.Stage.Step(king, () => there++);

            stage.Stage.End();

            Assert.AreEqual("", stage.Walks.TickOf(stage.Stage.Tick));
            Assert.AreEqual(0, there);
        }

        [Test]
        public void NorBeforeTheFirstBattle()
        {
            var stage = new BodyStage();
            stage.Stage.Tick();
            stage.Stage.End();
            Assert.IsEmpty(stage.Walks.Asked);
        }
    }
}
