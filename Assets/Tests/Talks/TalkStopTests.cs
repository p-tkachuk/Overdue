using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>The command with which a dialog ends the talk of one person.</summary>
    public sealed class TalkStopTests
    {
        private TalkStage stage;
        private Entity guard;

        [SetUp]
        public void SetUp()
        {
            stage = new TalkStage();
            guard = stage.Add("guard", 45f);
        }

        [Test]
        public void ItIsTheOnlyCommand() => Assert.That(stage.Dialogs.Names.Single(), Is.EqualTo("AI_TalkStop"));

        [Test]
        public void AfterATalkHeStaysAsHeStood()
        {
            stage.Begin("guard", "PlayerChar0");
            stage.Tick(TalkStage.TURN);
            stage.End("guard", "PlayerChar0");
            guard.Animation.Ask(new Act("amb_c", ActKind.Loop));
            stage.Stop("Guard");
            stage.Tick(2 * (int)TalkStage.WATCH);
            Assert.That(guard.Angles.Y, Is.EqualTo(270f).Within(TalkStage.DEGREE));
            Assert.That(guard.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(guard.Animation.IsAsked, Is.True);
        }

        [Test]
        public void WhoTurnsBackAlreadyGoesOnWithThat()
        {
            guard.PutAt(guard.Place, new Vector3(0f, 180f, 0f));
            guard.Talk = new TalkState { TurnsBack = true };
            stage.Stop("guard");
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Angles.Y, Is.EqualTo(45f).Within(TalkStage.DEGREE));
        }

        [Test]
        public void InATalkItEndsForHimAloneUntilTheWindowCloses()
        {
            stage.Begin("guard", "PlayerChar0", plays: "talk_a");
            stage.Stop("guard");
            Assert.That(guard.Talk.IsTalking, Is.False);
            Assert.That(guard.Talk.TurnsBack, Is.True);
            Assert.That(guard.Talk.WatchesUntil, Is.Zero);
            Assert.That(guard.Animation.IsAsked, Is.False);
            Assert.That(stage.Hero.Talk.IsTalking, Is.True);
            Assert.That(stage.IsHeroHeld, Is.True);

            stage.End("guard", "PlayerChar0");
            Assert.That(guard.Talk.WatchesUntil, Is.Not.Zero, "The leader still talked, so it ends for both again.");
        }

        [Test]
        public void WhoHasAWayOfHisOwnGoesOnWithIt()
        {
            guard.Walk = new WalkState { Corner = stage.Add("corner") };
            stage.Begin("guard", "PlayerChar0");
            stage.Stop("guard");
            Assert.That(guard.Talk?.TurnsBack ?? false, Is.False);
        }

        [Test]
        public void TheLeaderIsFree()
        {
            stage.Begin("guard", "PlayerChar0", listenerPlays: "amb_a");
            stage.Stop("PlayerChar0");
            Assert.That(stage.Hero.Talk, Is.Null);
            Assert.That(stage.IsHeroHeld, Is.False);
            Assert.That(stage.Hero.Animation.IsAsked, Is.False);
            Assert.That(guard.Talk.IsTalking, Is.True);
        }

        [Test]
        public void AShortNameComesBeforeATargetnameAndThatBeforeASequence()
        {
            Entity bySequence = stage.Add("third", 0f, "sequence", "ann");
            Entity byTarget = stage.Add("ann");
            Entity byClass = stage.Add("friend", Vector3.Zero, 0f, Nature.Member, "classname", "character_ann");
            foreach (Entity expected in new[] { byClass, byTarget, bySequence })
            {
                foreach (Entity one in new[] { byClass, byTarget, bySequence })
                {
                    one.Talk = new TalkState { With = stage.Hero, IsTalking = true };
                }

                stage.Stop("ann");
                Assert.That(expected.Talk.IsTalking, Is.False);
                Assert.That(
                    new[] { byClass, byTarget, bySequence }.Count(one => one.Talk.IsTalking), Is.EqualTo(2));
                stage.Level.Remove(expected);
                byTarget = byTarget == expected ? stage.Add("other") : byTarget;
                byClass = byClass == expected ? stage.Add("another") : byClass;
            }
        }

        [Test]
        public void NothingComesOfALineThatNamesNobody()
        {
            stage.Add("door", Vector3.Zero, 0f, Nature.Thing);
            stage.Begin("guard", "PlayerChar0");
            foreach (string name in new[] { string.Empty, "nobody", "door", "playerchar1", "playerchar" })
            {
                stage.Stop(name);
            }

            Assert.That(guard.Talk.IsTalking && stage.Hero.Talk.IsTalking);
        }
    }
}
