using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>How those who fight stand and look as a battle begins.</summary>
    internal sealed class BodyArmTests
    {
        [TestCase("rat")]
        [TestCase("rat friend")]
        public void AnEnemyIsReadyToJumpAndSoIsAFriend(string record)
        {
            var stage = new BodyStage();
            Fighter who = stage.Bring(stage.Other(record));
            Occupy(who.Body);

            stage.Stage.Arm(who);

            Assert.AreEqual("atakamb_a", who.Body.Animation.Own);
            Assert.AreEqual("monster_rat.mda", who.Body.Look.Model);
            Assert.AreEqual((false, true, Driver.Battle), StateOf(who.Body));
            CollectionAssert.Contains(stage.Walks.Asked, $"stop {who.Body.Number}");
            Assert.IsEmpty(stage.Held);
        }

        [Test]
        public void OneOfThePartyPutsHisArmourOn()
        {
            var stage = new BodyStage();
            Fighter who = stage.Bring(stage.Member("Vex"));
            Vector3 highest = who.Body.Highest;
            Occupy(who.Body);

            stage.Stage.Arm(who);

            Assert.AreEqual("character_vex_com.mda", who.Body.Look.Model);
            Assert.AreEqual("amb_a", who.Body.Animation.Own);
            Assert.AreEqual("character_vex", who.Body.Words["classname"]);
            Assert.AreEqual(highest, who.Body.Highest);
            Assert.AreEqual((false, true, Driver.Battle), StateOf(who.Body));
            CollectionAssert.Contains(stage.Walks.Asked, $"stop {who.Body.Number}");
            Assert.IsEmpty(stage.Log);
        }

        [TestCase(Phase.Opening, false)]
        [TestCase(Phase.Arriving, false)]
        [TestCase(Phase.Fighting, true)]
        public void ACompanionGoesOnWithWhatTheOpeningHadHimPlay(Phase phase, bool isOver)
        {
            var stage = new BodyStage();
            Fighter who = stage.Bring(stage.Member("Brill"));
            stage.Battle.Phase = phase;
            Occupy(who.Body);

            stage.Stage.Arm(who);

            Assert.AreEqual((!isOver, isOver, Driver.Battle), StateOf(who.Body));
            CollectionAssert.Contains(stage.Walks.Asked, $"stop {who.Body.Number}", "He follows nobody.");
        }

        [Test]
        public void WhoStopsFollowingIsSeenWholeAndSoIsHisLeader()
        {
            var stage = new BodyStage();
            Fighter oona = stage.Bring(stage.Member("Oona")), brill = stage.Bring(stage.Member("Brill"));
            stage.Oona.Walk = new WalkState { Follows = stage.Vex };
            foreach (Entity one in new[] { stage.Vex, stage.Oona, stage.Brill })
            {
                one.Look.Blend = Blend.Mixes;
                one.Look.Alpha = 0.5f;
            }

            stage.Stage.Arm(brill);
            Assert.AreEqual((Blend.Mixes, 0.5f), (stage.Brill.Look.Blend, stage.Brill.Look.Alpha));
            Assert.AreEqual((Blend.Mixes, 0.5f), (stage.Vex.Look.Blend, stage.Vex.Look.Alpha));

            stage.Stage.Arm(oona);
            Assert.AreEqual((Blend.Covers, 1f), (stage.Oona.Look.Blend, stage.Oona.Look.Alpha));
            Assert.AreEqual((Blend.Covers, 1f), (stage.Vex.Look.Blend, stage.Vex.Look.Alpha));
        }

        [Test]
        public void WithoutArmourHeStaysAsHeIs()
        {
            var stage = new BodyStage();
            Fighter who = stage.Bring(stage.Member("Vex"));
            who.Body.SetWord("classname", "character_lost");

            stage.Stage.Arm(who);

            Assert.AreEqual("character_vex.mda", who.Body.Look.Model);
            Assert.AreEqual(1, stage.Log.Count);
        }

        [Test]
        public void TheWeaponThatHeWearsIsInHisHand()
        {
            var stage = new BodyStage();
            Fighter who = stage.Bring(stage.Member(
                "Vex", null, 10f, "nothing", "belt item_belt", "weapon item_axe", "weapon item_bow"));
            who.Body.PutAt(new Vector3(1f, 2f, 3f), new Vector3(0f, 30f, 0f));

            stage.Stage.Arm(who);

            Assert.AreEqual(new[] { "item_axe at 1 2 3 facing 0 30 0" }, stage.Made);
            Assert.AreEqual(new[] { "item_axe glue_a character_vex hand_r" }, stage.Held);
            Assert.AreEqual(Stops.Nothing, stage.OfClass("item_axe").Stops);
            Assert.IsEmpty(stage.Log);
        }

        [TestCase(0)]
        [TestCase(0, "belt item_belt")]
        [TestCase(0, "weapon")]
        [TestCase(0, "weapon", "weapon item_axe", Description = "Only the first one counts.")]
        [TestCase(1, "weapon item_lost")]
        public void SomeHandsStayEmpty(int lines, params string[] worn)
        {
            var stage = new BodyStage();
            stage.Stage.Arm(stage.Bring(stage.Member("Vex", null, 10f, worn)));

            Assert.IsEmpty(stage.Held);
            Assert.IsEmpty(stage.Made);
            Assert.AreEqual(lines, stage.Log.Count);
        }

        // He plays something, and is in a talk.
        private static void Occupy(Entity who)
        {
            who.Animation.Ask(new Act("talk_a", ActKind.Loop));
            who.Talk = new TalkState { IsTalking = true };
            who.Take(Driver.Talk);
        }

        /// <summary>Whether he talks and plays something, whether that is over, and who has him then.</summary>
        private static (bool IsBusy, bool IsFree, Driver Driver) StateOf(Entity who)
        {
            Driver driver = who.Driver;
            who.LetGo(Driver.Battle);
            bool talks = who.Talk != null && who.Driver == Driver.Talk && who.Animation.IsAsked;
            bool isFree = who.Talk == null && who.Driver == Driver.Nobody && !who.Animation.IsAsked;
            who.Take(Driver.Battle);
            return (talks, isFree, driver);
        }
    }
}
