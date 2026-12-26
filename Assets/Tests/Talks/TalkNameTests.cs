using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Who is meant by the two names of a window.</summary>
    public sealed class TalkNameTests
    {
        private TalkStage stage;

        [SetUp]
        public void SetUp() => stage = new TalkStage();

        [Test]
        public void ASequenceComesBeforeATargetnameAndTheFirstOfSeveralCounts()
        {
            Entity byTarget = stage.Add("guard");
            Entity bySequence = stage.Add("other", 0f, "sequence", "Guard");
            stage.Add("third", 0f, "sequence", "guard");
            stage.Begin("GUARD", "PlayerChar0");
            Assert.That(bySequence.Talk?.With, Is.EqualTo(stage.Hero));
            Assert.That(byTarget.Talk, Is.Null);
            Assert.That(stage.Hero.Talk.With, Is.EqualTo(bySequence));
        }

        [Test]
        public void ATargetnameIsFoundInAnyCase()
        {
            Entity guard = stage.Add("guard");
            stage.Add("guard");
            stage.Begin("PLAYERCHAR0", "Guard");
            Assert.That(guard.Talk?.With, Is.EqualTo(stage.Hero));
        }

        [Test]
        public void APlaceInThePartyIsNoWord()
        {
            Entity second = stage.Add("anybody");
            Entity third = stage.Add("somebody");
            Entity named = stage.Add("playerchar1", 0f, "sequence", "playerchar2");
            stage.Begin("playerchar1", "playerchar2");
            Assert.That(named.Talk, Is.Null, "Nobody is at these places.");

            stage.Level.Companions[0] = second;
            stage.Level.Companions[1] = third;
            stage.Begin("playerchar1", "playerchar2");
            Assert.That(second.Talk?.With, Is.EqualTo(third));
            Assert.That(third.Talk?.With, Is.EqualTo(second));

            stage.Begin("playerchar1", "PlayerChar0");
            Assert.That(second.Talk.With, Is.EqualTo(stage.Hero));
        }

        [Test]
        public void TheWorldIsNotFoundEvenToPlay()
        {
            stage.Begin("1:1", "PlayerChar0", plays: "amb_a", listenerPlays: "amb_c");
            Assert.That(stage.Level.Find(0).Animation.IsAsked, Is.False);
            Assert.That(stage.Hero.Animation.IsAsked, Is.False, "The speaker is missing.");
        }

        [Test]
        public void TheWorldAClassAndAShortNameTalkWithNobody()
        {
            Entity ann = stage.Add("friend", new Vector3(0f, 50f, 0f), 0f, Nature.Member, "classname", "character_ann");
            foreach (string name in new[] { "1:1", "character_ann", "ann", string.Empty })
            {
                stage.Begin(name, "PlayerChar0");
            }

            Assert.That(ann.Talk, Is.Null);
            Assert.That(stage.Level.Find(0).Talk, Is.Null);
            Assert.That(stage.Hero.Talk, Is.Null);
            Assert.That(stage.IsHeroHeld, Is.False);
        }

        [Test]
        public void TheChosenOneIsMeantByHisTargetnameElseByHisSequence()
        {
            Entity first = stage.Add("twin");
            stage.Choice.PointedAt = stage.Add("twin", 0f, "sequence", "60:0501");
            stage.Begin("_Click_", "PlayerChar0");
            Assert.That(first.Talk?.With, Is.EqualTo(stage.Hero), "The first of that name talks.");
            Assert.That(stage.Choice.PointedAt.Talk, Is.Null);

            Entity unnamed = stage.Add(string.Empty, 0f, "sequence", "60:0502");
            stage.Choice.PointedAt = unnamed;
            stage.Begin("PlayerChar0", "_click_");
            Assert.That(unnamed.Talk?.With, Is.EqualTo(stage.Hero));
        }

        [Test]
        public void WithoutAChosenOneNobodyTalks()
        {
            stage.Add(string.Empty);
            stage.Add("_click_");
            stage.Begin("_click_", "PlayerChar0");
            stage.End("_click_", "PlayerChar0");
            Assert.That(stage.Hero.Talk, Is.Null);
        }

        [Test]
        public void ThingsDoNotTalk()
        {
            Entity door = stage.Add("door", new Vector3(0f, 50f, 0f), 0f, Nature.Thing);
            Entity puppet = stage.Add("car", new Vector3(0f, 50f, 0f), 0f, Nature.Puppet);
            var plain = stage.Level.Add(puppet.Words);
            plain.SetWord("targetname", "plain");
            foreach (string name in new[] { "door", "car", "plain" })
            {
                stage.Begin(name, "PlayerChar0");
                stage.Begin("PlayerChar0", name);
            }

            Assert.That(door.Talk ?? puppet.Talk ?? plain.Talk ?? stage.Hero.Talk, Is.Null);
            Assert.That(stage.IsHeroHeld, Is.False);
        }

        [TestCase(Nature.Member)]
        [TestCase(Nature.Scavenger)]
        [TestCase(Nature.Flyer)]
        public void WhoCanWalkOrFlyTalks(Nature nature)
        {
            Entity who = stage.Add("who", new Vector3(0f, 50f, 0f), 0f, nature);
            stage.Begin("who", "PlayerChar0");
            Assert.That(who.Talk?.With, Is.EqualTo(stage.Hero));
        }
    }
}
