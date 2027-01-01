using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>Somebody leaves the party.</summary>
    public sealed class PartyLeaveTests
    {
        private static readonly Vector3 BEHIND = new Vector3(96f, 0f, 0f);

        private PartyStage stage;
        private Entity boots, rho, pal;

        [SetUp]
        public void Begin()
        {
            stage = new PartyStage("Boots", "Rho", "PAL").Enter();
            boots = stage.Who("boots");
            rho = stage.Who("rho");
            pal = stage.Who("pal");
        }

        [TestCase("remove_npc_from_party rho")]
        [TestCase("remove_npc_from_party RHO 0")]
        public void HeStandsWhereHeIs(string line)
        {
            rho.Look.Blend = Blend.Adds;
            rho.Look.Alpha = 0.5f;
            rho.Look.IsHidden = true;
            rho.Walk.Errand = new Errand();

            stage.Say(line);
            stage.Tick();
            stage.Frame();

            Assert.That(stage.InTheParty, Is.EqualTo("Boots* PAL"));
            Assert.That(stage.InTheLevel, Is.EqualTo("boots pal -"));
            Assert.That(rho.Place, Is.EqualTo(PartyStage.HOME - BEHIND));
            Assert.That(stage.Following("rho"), Is.EqualTo("-"));
            Assert.That(rho.Walk.Errand, Is.Null);
            Assert.That(rho.Stops, Is.EqualTo(Stops.Box));
            Assert.That(rho.Look.Blend, Is.EqualTo(Blend.Covers));
            Assert.That(rho.Look.Alpha, Is.EqualTo(1f));
            Assert.That(rho.Look.IsHidden, Is.True);
        }

        [Test]
        public void TheOthersMoveUpOnTheSameWay()
        {
            int way = stage.Walks.WayBehind(boots);

            stage.Say("remove_npc_from_party rho");
            stage.Tick();

            Assert.That(stage.Following("pal"), Is.EqualTo("boots 96"));
            Assert.That(pal.Place, Is.EqualTo(PartyStage.HOME - BEHIND));
            Assert.That(stage.Walks.WayBehind(boots), Is.EqualTo(way));
        }

        [Test]
        public void WithAOneHeGoesOutOfTheLevel()
        {
            stage.Say("remove_npc_from_party rho 1");

            Assert.That(stage.Level.Entities, Has.No.Member(rho));
            Assert.That(stage.InTheLevel, Is.EqualTo("boots pal -"));
            Assert.That(stage.Following("pal"), Is.EqualTo("boots 96"));
        }

        [Test]
        public void TheOthersFollowAnewAlsoWhenItIsNobodyOfTheParty()
        {
            rho.Walk.Errand = new Errand();

            stage.Say("remove_npc_from_party paco");

            Assert.That(stage.InTheParty, Is.EqualTo("Boots* Rho PAL"));
            Assert.That(rho.Walk.Errand, Is.Null);
            Assert.That(stage.Following("rho"), Is.EqualTo("boots 96"));
            Assert.That(stage.Following("pal"), Is.EqualTo("boots 192"));
        }

        [TestCase("remove_npc_from_party boots", true)]
        [TestCase("remove_npc_from_party boots 1", false)]
        public void WhenTheLeaderLeavesTheNextOneLeads(string line, bool isThere)
        {
            int way = stage.Walks.WayBehind(boots);
            stage.Holds.Take(Holder.Talk, Things.Leader);

            stage.Say(line);
            stage.Tick();

            Assert.That(stage.InTheParty, Is.EqualTo("Rho* PAL"));
            Assert.That(stage.InTheLevel, Is.EqualTo("rho pal -"));
            Assert.That(rho.Place, Is.EqualTo(PartyStage.HOME - BEHIND));
            Assert.That(rho.Stops, Is.EqualTo(Stops.Box));
            Assert.That(stage.Following("pal"), Is.EqualTo("rho 96"));
            Assert.That(stage.Walks.WayBehind(rho), Is.EqualTo(way));
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(stage.Who("boots") != null, Is.EqualTo(isThere));
            if (isThere)
            {
                Assert.That(boots.Place, Is.EqualTo(PartyStage.HOME));
                Assert.That(boots.Stops, Is.EqualTo(Stops.Box));
                Assert.That(stage.Following("boots"), Is.EqualTo("-"));
            }
        }

        [Test]
        public void AfterTheLastNobodyLeads()
        {
            stage.Say("remove_npc_from_party rho", "remove_npc_from_party pal", "remove_npc_from_party boots");

            Assert.That(stage.InTheParty, Is.Empty);
            Assert.That(stage.InTheLevel, Is.EqualTo("- - -"));
            Assert.That(stage.Level.Entities, Has.Member(boots));
        }

        [Test]
        public void HisRecordSaysWhereHeStoodLast()
        {
            stage.Say("remove_npc_from_party rho", "remove_npc_from_party pal 1");

            Assert.That(stage.Party.Find("Rho").Place, Is.EqualTo(PartyStage.HOME - BEHIND));
            Assert.That(stage.Party.Find("PAL").Place, Is.EqualTo(PartyStage.HOME - BEHIND * 2f));
        }

        // As when a dialog has somebody join only for the story, right before a scene with the others.
        [Test]
        public void OneWhoWasMadeOnlyNowIsNotLeftInTheLevel()
        {
            stage.Say("remove_npc_from_party rho", "add_npc_to_party paco");
            Entity paco = stage.Who("paco");

            stage.Say("remove_npc_from_party paco");
            stage.Tick();

            Assert.That(stage.InTheLevel, Is.EqualTo("boots pal -"));
            Assert.That(stage.Level.Entities, Has.No.Member(paco));
            Assert.That(stage.Party.Others, Has.Member(stage.Party.Find("Paco")), "The story has him.");
            Assert.That(stage.Level.Entities, Has.Member(rho), "He was there before.");

            stage.Say("add_npc_to_party paco");
            Assert.That(stage.InTheLevel, Is.EqualTo("boots pal paco"));
        }

        [Test]
        public void OneWhoHasHadHisPlaceBehindTheLeaderStaysThere()
        {
            stage.Say("remove_npc_from_party rho", "add_npc_to_party paco");
            stage.Tick();

            stage.Say("remove_npc_from_party paco");

            Assert.That(stage.Who("paco").Place, Is.EqualTo(PartyStage.HOME - BEHIND * 2f));
        }

        [Test]
        public void OneWhoIsTakenBackAtOnceStaysWhereHeStood()
        {
            stage.Say("remove_npc_from_party rho", "add_npc_to_party rho", "remove_npc_from_party rho");

            Assert.That(rho.Place, Is.EqualTo(PartyStage.HOME - BEHIND));
        }
    }
}
