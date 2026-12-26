using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What changes as a window opens in which somebody talks.</summary>
    public sealed class TalkBeginTests
    {
        private TalkStage stage;
        private Entity guard;

        [SetUp]
        public void SetUp()
        {
            stage = new TalkStage();
            guard = stage.Add("guard");
        }

        [Test]
        public void EachIsTheOthers()
        {
            stage.Begin("guard", "PlayerChar0");
            Assert.That(guard.Talk.With, Is.EqualTo(stage.Hero));
            Assert.That(stage.Hero.Talk.With, Is.EqualTo(guard));
            Assert.That(guard.Talk.IsTalking && stage.Hero.Talk.IsTalking);
            Assert.That(guard.Driver, Is.EqualTo(Driver.Nobody), "That is for the tick.");
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
            Assert.That(stage.Holds.Of(Things.Keys), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void OnlyWhoIsToTurnTurns()
        {
            stage.Begin("guard", "PlayerChar0", speakerTurns: true, listenerTurns: false);
            Assert.That(guard.Talk.Turns, Is.True);
            Assert.That(guard.Talk.Stays, Is.False);
            Assert.That(stage.Hero.Talk.Turns, Is.False);
            Assert.That(stage.Hero.Talk.Stays, Is.True);
        }

        [Test]
        public void ALaterWindowNeitherStopsATurnNorForgetsThatSomebodyWasToStay()
        {
            stage.Begin("guard", "PlayerChar0", speakerTurns: false, listenerTurns: true);
            stage.Begin("PlayerChar0", "guard", speakerTurns: false, listenerTurns: true);
            Assert.That(guard.Talk.Stays && guard.Talk.Turns, "First he was to stay, and then to turn.");
            Assert.That(stage.Hero.Talk.Stays && stage.Hero.Talk.Turns, "First he was to turn, and then to stay.");
        }

        [Test]
        public void WhenTheTwoTalkAlreadyTheListenerTurnsInPlaceOfTheSpeaker()
        {
            stage.Begin("guard", "PlayerChar0", speakerTurns: false, listenerTurns: false);
            stage.Begin("guard", "PlayerChar0", speakerTurns: true, listenerTurns: false);
            Assert.That(guard.Talk.Turns, Is.False);
            Assert.That(stage.Hero.Talk.Turns, Is.True);
        }

        [Test]
        public void WhoTalksWithAThirdOneBeginsAnew()
        {
            Entity clerk = stage.Add("clerk");
            stage.Begin("guard", "PlayerChar0", speakerTurns: false, listenerTurns: false);
            stage.Begin("clerk", "PlayerChar0", speakerTurns: false, listenerTurns: false);

            // For the guard the leader is the other one still, but not the other way round.
            stage.Begin("guard", "PlayerChar0", speakerTurns: true, listenerTurns: false);
            Assert.That(guard.Talk.Turns, Is.True);
            Assert.That(stage.Hero.Talk.Turns, Is.False);
            Assert.That(clerk.Talk.With, Is.EqualTo(stage.Hero));
        }

        [Test]
        public void WhatCameAfterTheLastTalkIsOver()
        {
            guard.Talk = new TalkState { WatchesUntil = 120, TurnsBack = true };
            stage.Begin("PlayerChar0", "guard");
            Assert.That(guard.Talk.WatchesUntil, Is.Zero);
            Assert.That(guard.Talk.TurnsBack, Is.False);
        }

        [Test]
        public void TwoOthersDoNotHoldTheLeader()
        {
            stage.Add("clerk");
            stage.Begin("guard", "clerk");
            Assert.That(guard.Talk.IsTalking);
            Assert.That(stage.IsHeroHeld, Is.False);
            Assert.That(stage.Hero.Talk, Is.Null);
        }

        [Test]
        public void EachPlaysSomethingOnceBehindWhatIsThere()
        {
            guard.Animation.Ask(new Act("gest_b", ActKind.Once));
            stage.Begin("guard", "PlayerChar0", plays: "talk_a", listenerPlays: "amb_h");
            Assert.That(guard.Animation.Asked.Select(act => act.Sequence), Is.EqualTo(new[] { "gest_b", "talk_a" }));
            Assert.That(guard.Animation.Asked[1].Kind, Is.EqualTo(ActKind.Once));
            Assert.That(stage.Hero.Animation.Asked.Single().Sequence, Is.EqualTo("amb_h"));
        }

        [Test]
        public void WithoutAnAnimationNothingIsAsked()
        {
            stage.Begin("guard", "PlayerChar0");
            Assert.That(guard.Animation.IsAsked, Is.False);
            Assert.That(stage.Hero.Animation.IsAsked, Is.False);
        }

        [Test]
        public void WhoIsAloneOrAThingPlaysToo()
        {
            Entity door = stage.Add("door", Vector3.Zero, 0f, Nature.Thing);
            stage.Begin("door", "nobody", plays: "open_a", listenerPlays: "amb_a");
            Assert.That(door.Animation.Asked.Single().Sequence, Is.EqualTo("open_a"));

            stage.Begin("nobody", "guard", listenerPlays: "amb_c");
            Assert.That(guard.Animation.Asked.Single().Sequence, Is.EqualTo("amb_c"));
        }

        [Test]
        public void WhenTheSpeakerIsMissingWhoIsToPlayNobodyPlays()
        {
            stage.Begin("nobody", "guard", plays: "talk_a", listenerPlays: "amb_c");
            Assert.That(guard.Animation.IsAsked, Is.False);
        }

        [Test]
        public void AMemberOfThePartyPlaysByHisShortNameToo()
        {
            Entity ann = stage.Add("friend", Vector3.Zero, 0f, Nature.Member, "classname", "character_ann");
            stage.Begin("Ann", "ann", plays: "talk_a", listenerPlays: "gest_a");
            Assert.That(ann.Animation.Asked.Select(act => act.Sequence), Is.EqualTo(new[] { "talk_a", "gest_a" }));

            Entity clerk = stage.Add("other", 0f, "classname", "character_clerk");
            stage.Begin("clerk", "PlayerChar0", plays: "talk_a");
            Assert.That(clerk.Animation.IsAsked, Is.False, "He is none of those who can be in the party.");

            Entity named = stage.Add("ann");
            stage.Begin("ann", "PlayerChar0", plays: "gest_c");
            Assert.That(named.Animation.Asked.Single().Sequence, Is.EqualTo("gest_c"), "Other names come first.");
        }
    }
}
