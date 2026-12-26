using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Somebody joins the party while the level runs.</summary>
    public sealed class PartyJoiningTests
    {
        private static readonly Vector3 CORNER = new Vector3(-50f, 60f, 70f);

        [Test]
        public void HeFollowsBehindThoseWhoFollowAlready()
        {
            PartyStage stage = new PartyStage("Boots", "Rho").Enter();
            Entity rho = stage.Who("rho");
            var errand = new Errand();
            rho.Walk.Errand = errand;

            stage.Say("add_npc_to_party pal");

            Assert.That(stage.InTheParty, Is.EqualTo("Boots* Rho PAL"));
            Assert.That(stage.InTheLevel, Is.EqualTo("boots rho pal"));
            Assert.That(stage.Following("pal"), Is.EqualTo("boots 192"));
            Assert.That(rho.Walk.Errand, Is.SameAs(errand));
        }

        [TestCase("rho", "Boots* Rho PAL")]
        [TestCase("paco", "Boots* Rho PAL")]
        public void NothingHappensForOneInItAndWhenItIsFull(string name, string after)
        {
            PartyStage stage = new PartyStage("Boots", "Rho", "PAL").Enter();
            Entity rho = stage.Who("rho");
            rho.Walk.Errand = new Errand();
            int count = stage.Level.Entities.Count;

            stage.Say("add_npc_to_party " + name);

            Assert.That(stage.InTheParty, Is.EqualTo(after));
            Assert.That(stage.Level.Entities.Count, Is.EqualTo(count));
            Assert.That(rho.Walk.Errand, Is.Not.Null);
            Assert.That(stage.Logged, Is.Empty);
        }

        [Test]
        public void ANewOneIsMadeWhereTheLeaderStands()
        {
            PartyStage stage = new PartyStage("Boots").Enter();
            stage.Level.Leader.PutAt(CORNER, new Vector3(0f, 90f, 0f));

            stage.Say("add_npc_to_party rho");

            Entity rho = stage.Level.Companions[0];
            Assert.That(rho.Place, Is.EqualTo(CORNER));
            Assert.That(rho.Angles, Is.EqualTo(new Vector3(0f, 90f, 0f)));
            Assert.That(rho.Words["classname"], Is.EqualTo("character_rho"));
        }

        [Test]
        public void WhoeverIsNewToTheStoryTakesThePlaceOfTheMapsOwn()
        {
            var stage = new PartyStage("Boots");
            Entity first = stage.Add("character_rho", CORNER), second = stage.Add("character_rho", CORNER);

            stage.Enter().Say("add_npc_to_party rho");

            Assert.That(stage.Level.Entities, Has.No.Member(first));
            Assert.That(stage.Level.Entities, Has.Member(second));
            Assert.That(stage.Level.Companions[0], Is.Not.SameAs(second));
            Assert.That(stage.Following("rho"), Is.EqualTo("-"));
            Assert.That(stage.Level.Companions[0].Walk.Follows, Is.SameAs(stage.Level.Leader));
        }

        [Test]
        public void WhoeverHasARecordIsTheFirstOfHisClassWhoIsThere()
        {
            var stage = new PartyStage("Boots");
            stage.Members.Meet(stage.Party, "Rho");
            Entity first = stage.Add("Character_Rho", CORNER);
            stage.Add("character_rho", Vector3.One);
            int count = stage.Level.Entities.Count;

            stage.Enter().Say("add_npc_to_party RHO");

            Assert.That(stage.Level.Companions[0], Is.SameAs(first));
            Assert.That(stage.Level.Entities.Count, Is.EqualTo(count));
        }

        [Test]
        public void WhoeverComesBackIsTheOneHeWas()
        {
            var stage = new PartyStage("Boots", "Rho");
            stage.Add("character_rho", CORNER);
            stage.Enter();
            Entity rho = stage.Level.Companions[0];

            stage.Say("remove_npc_from_party rho", "add_npc_to_party rho");

            Assert.That(stage.Level.Companions[0], Is.SameAs(rho));
        }

        [Test]
        public void WhoeverWaitedAtAStartJoinsFromThere()
        {
            var stage = new PartyStage("Boots");
            stage.Members.Meet(stage.Party, "Rho");
            stage.Add("character_rho", Vector3.One);
            stage.Add("info_party_start", CORNER, "target", "rho");
            stage.Enter();

            stage.Say("add_npc_to_party rho");

            Assert.That(stage.Level.Companions[0].Place, Is.EqualTo(CORNER));
        }

        [Test]
        public void WhoeverWasTakenOutOfTheLevelGetsANewOneWhenHeJoins()
        {
            PartyStage stage = new PartyStage("Boots", "Rho", "PAL").Enter();
            stage.Say("AI_GrabEntity rho rho", "AI_DestroyEntity rho", "remove_npc_from_party paco");
            Assert.That(stage.InTheLevel, Is.EqualTo("boots - pal"));
            Assert.That(stage.Following("pal"), Is.EqualTo("boots 96"));

            stage.Say("remove_npc_from_party rho", "add_npc_to_party rho");

            Assert.That(stage.InTheLevel, Is.EqualTo("boots pal rho"));
            Assert.That(stage.Following("rho"), Is.EqualTo("boots 192"));
        }

        [Test]
        public void TheFirstOfAnEmptyPartyLeads()
        {
            var stage = new PartyStage();
            stage.Members.Meet(stage.Party, "Boots");
            Entity boots = stage.Add("character_boots", CORNER);

            stage.Enter().Say("add_npc_to_party boots");

            Assert.That(stage.InTheParty, Is.EqualTo("Boots*"));
            Assert.That(stage.Level.Leader, Is.SameAs(boots));
            Assert.That(boots.Place, Is.EqualTo(CORNER));
            Assert.That(boots.Walk?.Follows, Is.Null);
        }

        [Test]
        public void TheOneWhoLeadsTheLevelAlreadyIsHe()
        {
            var stage = new PartyStage();
            stage.Add("character_boots", CORNER);
            Entity boots = stage.Add("character_boots", PartyStage.HOME);
            stage.Level.Leader = boots;
            int count = stage.Level.Entities.Count;

            stage.Enter().Say("add_npc_to_party boots");

            Assert.That(stage.Level.Leader, Is.SameAs(boots));
            Assert.That(stage.Level.Entities.Count, Is.EqualTo(count));
        }

        [TestCase("add_npc_to_party nobody")]
        [TestCase("set_party_leader nobody")]
        public void ANameThatNobodyHasIsLogged(string line)
        {
            PartyStage stage = new PartyStage("Boots").Enter();

            stage.Say(line);

            Assert.That(stage.InTheParty, Is.EqualTo("Boots*"));
            Assert.That(stage.Logged, Has.Count.EqualTo(1));
            Assert.That(stage.Logged[0], Does.Contain("nobody").And.Contain(line.Split(' ')[0]));
        }
    }
}
