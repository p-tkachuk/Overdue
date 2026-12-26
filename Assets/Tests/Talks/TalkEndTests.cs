using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What changes as a window closes in which somebody talked.</summary>
    public sealed class TalkEndTests
    {
        private TalkStage stage;
        private Entity guard;
        private Entity clerk;

        [SetUp]
        public void SetUp()
        {
            stage = new TalkStage();
            guard = stage.Add("guard");
            clerk = stage.Add("clerk");
        }

        [Test]
        public void TheLeaderIsFreeAndHasNothingToDoWithItAnyMore()
        {
            stage.Holds.Take(Holder.Talk, Things.Pointer);
            stage.Begin("guard", "PlayerChar0", listenerPlays: "amb_a");
            stage.End("guard", "PlayerChar0");
            Assert.That(stage.Hero.Talk, Is.Null);
            Assert.That(stage.Hero.Animation.IsAsked, Is.False);
            Assert.That(stage.IsHeroHeld, Is.False);
            Assert.That(stage.Holds.Of(Things.Pointer), Is.EqualTo(Holder.Talk));
        }

        [Test]
        public void WhoTalkedWithTheLeaderLooksAfterHim()
        {
            stage.Begin("guard", "PlayerChar0");
            stage.Tick(4);
            stage.End("guard", "PlayerChar0");
            Assert.That(guard.Talk.IsTalking, Is.False);
            Assert.That(guard.Talk.With, Is.EqualTo(stage.Hero));
            Assert.That(guard.Talk.WatchesUntil, Is.EqualTo(stage.Level.Ticks + TalkStage.WATCH).Within(1));
            Assert.That(guard.Talk.TurnsBack, Is.False);
        }

        [Test]
        public void WhoWasToStayInOneOfTheWindowsTurnsBackAtOnce()
        {
            stage.Begin("PlayerChar0", "guard", listenerTurns: false);
            stage.Begin("PlayerChar0", "guard");
            stage.End("PlayerChar0", "guard");
            Assert.That(guard.Talk.WatchesUntil, Is.Zero);
            Assert.That(guard.Talk.TurnsBack, Is.True);
            Assert.That(guard.Talk.Stays, Is.False, "In the next talk he is not to stay.");
        }

        [Test]
        public void WhoTalkedWithSomebodyElseTurnsBackAtOnce()
        {
            stage.Begin("guard", "clerk");
            stage.End("guard", "clerk");
            Assert.That(guard.Talk.TurnsBack && clerk.Talk.TurnsBack);
            Assert.That(guard.Talk.WatchesUntil + clerk.Talk.WatchesUntil, Is.Zero);
        }

        [TestCase("path")]
        [TestCase("follows")]
        public void WhenTheListenerHasAWayOfHisOwnNeitherTurnsBack(string way)
        {
            clerk.Walk = new WalkState();
            clerk.Walk.Corner = way == "path" ? guard : null;
            clerk.Walk.Follows = way == "path" ? null : guard;
            stage.Begin("guard", "clerk");
            stage.End("guard", "clerk");
            Assert.That(guard.Talk?.TurnsBack ?? false, Is.False);
            Assert.That(clerk.Talk?.TurnsBack ?? false, Is.False);

            stage.Begin("clerk", "guard");
            stage.End("clerk", "guard");
            Assert.That(guard.Talk.TurnsBack && clerk.Talk.TurnsBack, "It is the speaker who has one now.");
        }

        [Test]
        public void WhoTalksOnAtOnceGoesOnTurning()
        {
            stage.Begin("guard", "PlayerChar0");
            stage.Tick();
            stage.End("guard", "PlayerChar0");
            Assert.That(guard.Talk.Turns, Is.True);
            stage.Begin("guard", "PlayerChar0", speakerTurns: false);
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Angles.Y, Is.EqualTo(270f).Within(TalkStage.DEGREE));
        }

        [Test]
        public void ALoopOfHisOwnComesBackForTheListener()
        {
            Entity cook = stage.Add("cook", 0f, "default_anim", "sit_b");
            stage.Begin("PlayerChar0", "cook", listenerPlays: "talk_a");
            stage.End("PlayerChar0", "cook");
            Assert.That(cook.Animation.Asked.Single().Sequence, Is.EqualTo("sit_b"));
            Assert.That(cook.Animation.Asked.Single().Kind, Is.EqualTo(ActKind.Loop));
        }

        [Test]
        public void WhoHasNoneGoesByHowHeMoves()
        {
            clerk.SetWord("default_anim", string.Empty);
            stage.Begin("guard", "clerk", plays: "talk_a", listenerPlays: "amb_a");
            stage.End("guard", "clerk");
            Assert.That(guard.Animation.IsAsked, Is.False);
            Assert.That(clerk.Animation.IsAsked, Is.False);
        }

        [Test]
        public void TheSpeakerGoesByHowHeMovesWhateverHeHasAndIs()
        {
            Entity cook = stage.Add("cook", 0f, "default_anim", "sit_b");
            stage.Begin("cook", "PlayerChar0", plays: "talk_a");
            stage.End("cook", "PlayerChar0");
            Assert.That(cook.Animation.IsAsked, Is.False);

            Entity door = stage.Add("door", Vector3.Zero, 0f, Nature.Thing);
            door.Animation.Ask(new Act("open_a", ActKind.Loop));
            guard.Animation.Ask(new Act("amb_c", ActKind.Loop));
            stage.End("door", "guard");
            Assert.That(door.Animation.IsAsked, Is.False);
            Assert.That(guard.Animation.IsAsked, Is.True, "Nobody of the two talked.");
        }

        [Test]
        public void WhenNeitherTalksNobodyLooksAfterAnybodyAndWhoTurnsBackGoesOn()
        {
            stage.Holds.Take(Holder.Talk, Things.Leader);
            guard.Talk = new TalkState { With = stage.Hero, WatchesUntil = 200, TurnsBack = true };
            clerk.Talk = new TalkState { With = stage.Hero, WatchesUntil = 200 };
            stage.End("guard", "clerk");
            Assert.That(guard.Talk.WatchesUntil, Is.Zero);
            Assert.That(guard.Talk.TurnsBack, Is.True);
            Assert.That(clerk.Talk?.WatchesUntil ?? 0, Is.Zero);
            Assert.That(clerk.Talk?.TurnsBack ?? false, Is.False);

            stage.End("guard", "PlayerChar0");
            Assert.That(stage.IsHeroHeld, Is.True, "He did not talk, so it is not for this to free him.");
        }

        [Test]
        public void OneWhoTalksIsEnoughToEndItForBoth()
        {
            stage.Begin("guard", "PlayerChar0");
            stage.Begin("clerk", "PlayerChar0");
            stage.End("clerk", "PlayerChar0");
            Assert.That(guard.Talk.IsTalking, Is.True, "His window is still open.");
            Assert.That(stage.IsHeroHeld, Is.False);

            stage.Hero.Animation.Ask(new Act("amb_a", ActKind.Loop));
            stage.End("PlayerChar0", "guard");
            Assert.That(guard.Talk.IsTalking, Is.False);
            Assert.That(guard.Talk.WatchesUntil, Is.Not.Zero);
            Assert.That(stage.Hero.Animation.IsAsked, Is.False);
        }

        [Test]
        public void WhoIsFoundAloneTurnsBack()
        {
            stage.Begin("guard", "PlayerChar0");
            stage.End("guard", "nobody");
            Assert.That(guard.Talk.IsTalking, Is.False);
            Assert.That(guard.Talk.TurnsBack, Is.True);
            stage.End("nobody", "PlayerChar0");
            Assert.That(stage.Hero.Talk, Is.Null);
            Assert.That(stage.IsHeroHeld, Is.False);
        }

        [Test]
        public void TheChosenOneIsWhoeverIsChosenNow()
        {
            stage.Choice.PointedAt = guard;
            stage.Begin("_click_", "PlayerChar0");
            stage.Choice.PointedAt = clerk;
            stage.End("_click_", "PlayerChar0");
            Assert.That(guard.Talk.IsTalking, Is.True);
            Assert.That(stage.Hero.Talk, Is.Null);
        }
    }
}
