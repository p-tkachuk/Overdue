using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Stories;
using Overdue.Walks;

namespace Overdue.Tests
{
    /// <summary>Rules of the party that meet each other.</summary>
    public sealed class PartyGapTests
    {
        private static readonly Vector3 FAR = new Vector3(-700f, 40f, 50f);

        private PartyStage stage;
        private Entity boots;
        private Entity rho;

        [SetUp]
        public void Begin()
        {
            stage = new PartyStage("Boots", "Rho").Enter();
            boots = stage.Who("boots");
            rho = stage.Who("rho");
        }

        // A dialog lets somebody lead for a few lines only.
        [Test]
        public void WhoeverLeadsAgainInTheSameCourseIsFreeAndTheOthersAreBehindHim()
        {
            boots.Walk = new WalkState { Errand = new Errand() };
            stage.Holds.Take(Holder.Talk, Things.Leader);
            int way = stage.Walks.WayBehind(boots);

            stage.Say("set_party_leader rho", "set_party_leader boots");
            stage.Tick();

            Assert.That(stage.InTheParty, Is.EqualTo("Boots* Rho"));
            Assert.That(stage.InTheLevel, Is.EqualTo("boots rho -"));
            Assert.That(boots.Walk.Errand, Is.Null);
            Assert.That(boots.Stops, Is.EqualTo(Stops.Box));
            Assert.That(stage.Following("boots"), Is.EqualTo("-"));
            Assert.That(stage.Following("rho"), Is.EqualTo("boots 96"));
            Assert.That(stage.Walks.WayBehind(boots), Is.EqualTo(way));
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void TheLeaderOfAPartyThatWaitsGoesOnWithWhatHeDoes()
        {
            stage.Say("create_party 1 paco");
            var errand = new Errand();
            boots.Walk = new WalkState { Errand = errand };
            boots.Look.Blend = Blend.Adds;
            boots.Look.Alpha = 0.5f;

            stage.Say("operate_on_party 1");

            Assert.That(boots.Walk.Errand, Is.SameAs(errand));
            Assert.That((boots.Look.Blend, boots.Look.Alpha), Is.EqualTo((Blend.Adds, 0.5f)));
            Assert.That(boots.Stops, Is.EqualTo(Stops.Nothing));
        }

        // In a save everybody who follows, follows the leader of the level.
        [Test]
        public void AfterASaveTheLeaderOfAPartyThatWaitsFollowsNobody()
        {
            stage = new PartyStage("Boots", "Rho");
            stage.Members.Meet(stage.Party, "Paco");
            var waiting = new WaitingParty(1) { Leader = "Paco", Place = FAR };
            waiting.Members.Add("Paco");
            stage.Party.Waiting.Add(waiting);
            Entity paco = stage.Add("character_paco", FAR);
            stage.Walks.Follow(paco, stage.Level.Leader, 96f);

            stage.Enter(isNew: false);
            stage.Tick();

            Assert.That(stage.Following("paco"), Is.EqualTo("-"));
            Assert.That(paco.Place, Is.EqualTo(FAR));
            Assert.That(paco.Stops, Is.EqualTo(Stops.Nothing));
        }

        [Test]
        public void AfterASaveTheLeaderOfAPartyThatWaitsLooksAsTheSaveHasHim()
        {
            stage = new PartyStage("Boots", "Rho");
            stage.Members.Meet(stage.Party, "Paco");
            var waiting = new WaitingParty(1) { Leader = "Paco", Place = FAR };
            waiting.Members.Add("Paco");
            stage.Party.Waiting.Add(waiting);
            Entity paco = stage.Add("character_paco", FAR);
            paco.Look.Blend = Blend.Adds;
            paco.Look.Alpha = 0.25f;

            stage.Enter(isNew: false);

            Assert.That((paco.Look.Blend, paco.Look.Alpha), Is.EqualTo((Blend.Adds, 0.25f)));
            Assert.That(paco.Stops, Is.EqualTo(Stops.Nothing));
        }

        [Test]
        public void GoingOverWritesWhereTheyStandWhoWaitFromThenOn()
        {
            stage.Say("create_party 1 paco");
            stage.Who("rho").PutAt(FAR, Vector3.Zero);

            stage.Say("operate_on_party 1");

            Assert.That(stage.Party.Find("Rho").Place, Is.EqualTo(FAR));
        }

        // Else the player could walk about while somebody talks.
        [TestCase("set_party_leader rho")]
        [TestCase("set_party_leader next")]
        [TestCase("remove_npc_from_party boots")]
        [TestCase("set_party_members 0 rho")]
        public void ADialogKeepsTheKeysWhenTheLeadPasses(string line)
        {
            stage.Holds.Take(Holder.Talk, Things.Keys | Things.Leader);

            stage.Say(line);

            Assert.That(stage.InTheLevel, Does.StartWith("rho"));
            Assert.That(stage.Holds.Of(Things.Keys), Is.EqualTo(Holder.Talk));
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
        }

        [TestCase("create_party 1 paco pal grumpos stiletto")]
        [TestCase("set_party_members 1 paco pal grumpos stiletto")]
        public void AFourthNameIsPassedOver(string line)
        {
            stage.Say(line);

            Assert.That(stage.Party.Waiting.Single().Members, Is.EqualTo(new[] { "Paco", "PAL", "Grumpos" }));
            Assert.That(stage.Who("stiletto"), Is.Null);
        }

        [Test]
        public void ANewRecordGoesByThoseWhoAreInThePartyBeforeTheLine()
        {
            stage.Say("set_party_members 0 paco grumpos");

            Assert.That(stage.Party.Find("Paco").Experience, Is.EqualTo(2));
            Assert.That(stage.Party.Find("Grumpos").Experience, Is.EqualTo(2));
        }

        [Test]
        public void ANewPartyFacesAsTheFirstOfItDoes()
        {
            stage.Add("character_paco", FAR).PutAt(FAR, new Vector3(0f, 70f, 0f));
            stage.Members.Meet(stage.Party, "Paco");

            stage.Say("create_party 1 paco");

            Assert.That(stage.Party.Waiting.Single().Place, Is.EqualTo(FAR));
            Assert.That(stage.Party.Waiting.Single().Yaw, Is.EqualTo(70f));
        }

        // The one who stays has to be stopped before he follows anew, and must not be the last on the way by that.
        [TestCase(true)]
        [TestCase(false)]
        public void TheWayStaysWhenOneLeavesAndTheOtherIsBusy(bool hasErrand)
        {
            stage.Say("add_npc_to_party pal");
            stage.Tick();
            Entity pal = stage.Who("pal");
            pal.Walk.Errand = hasErrand ? new Errand() : null;
            pal.Walk.StandsUntil = hasErrand ? 0 : 1000;
            int way = stage.Walks.WayBehind(boots);

            stage.Say("remove_npc_from_party rho");
            stage.Tick();

            Assert.That(stage.Following("pal"), Is.EqualTo("boots 96"));
            Assert.That(stage.Following("rho"), Is.EqualTo("-"));
            Assert.That(stage.Walks.WayBehind(boots), Is.EqualTo(way));
        }

        [Test]
        public void TheNumbersStayWhenNobodyLeaves()
        {
            stage.Say("add_npc_to_party pal");
            stage.Story.Variables.Set("rho_in_party", 0.0);

            stage.Say("remove_npc_from_party paco");

            Assert.That(stage.InNumbers(), Is.EqualTo("boots pal"));
        }
    }
}
