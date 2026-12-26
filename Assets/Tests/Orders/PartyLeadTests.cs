using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>Another one takes the lead of the party.</summary>
    public sealed class PartyLeadTests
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

        [Test]
        public void ByNameHeLeadsFromWhereHeStands()
        {
            boots.PutAt(PartyStage.HOME, new Vector3(0f, 30f, 0f));

            stage.Say("set_party_leader Pal");

            Assert.That(stage.InTheParty, Is.EqualTo("Boots Rho PAL*"));
            Assert.That(stage.InTheLevel, Is.EqualTo("pal boots rho"));
            Assert.That(stage.Level.Leader, Is.SameAs(pal));
            Assert.That(pal.Place, Is.EqualTo(PartyStage.HOME - BEHIND * 2f));
            Assert.That(pal.Angles, Is.EqualTo(Vector3.Zero));
            Assert.That(stage.Following("pal"), Is.EqualTo("-"));
            Assert.That(stage.Following("boots"), Is.EqualTo("pal 96"));
            Assert.That(stage.Following("rho"), Is.EqualTo("pal 192"));
        }

        [TestCase("set_party_leader rho", 1f)]
        [TestCase("set_party_leader pal", 2f)]
        [TestCase("set_party_leader next", 0f)]
        public void TheOthersStayOnTheSameWay(string line, float places)
        {
            int way = stage.Walks.WayBehind(boots);

            stage.Say(line);
            stage.Tick();

            Assert.That(stage.Walks.WayBehind(stage.Level.Leader), Is.EqualTo(way));
            Assert.That(boots.Place.X, Is.LessThan(PartyStage.HOME.X - 96f * places));
            foreach (Entity one in stage.Level.Companions)
            {
                Assert.That(one.Place, Is.EqualTo(stage.Level.Leader.Place - Vector3.UnitX * one.Walk.Distance));
            }
        }

        [Test]
        public void TheNextOneTakesThePlaceOfTheLast()
        {
            boots.PutAt(Vector3.One, new Vector3(0f, 30f, 0f));

            stage.Say("set_party_leader next");

            Assert.That(stage.InTheParty, Is.EqualTo("Boots Rho* PAL"));
            Assert.That(stage.InTheLevel, Is.EqualTo("rho boots pal"));
            Assert.That(rho.Place, Is.EqualTo(Vector3.One));
            Assert.That(rho.PlaceBefore, Is.EqualTo(Vector3.One));
            Assert.That(rho.Angles, Is.EqualTo(new Vector3(0f, 30f, 0f)));
            Assert.That(stage.Following("pal"), Is.EqualTo("rho 96"));
            Assert.That(stage.Following("boots"), Is.EqualTo("rho 192"));
        }

        [Test]
        public void AfterTheLastOneComesTheFirst()
        {
            stage.Say("set_party_leader pal", "set_party_leader NEXT");

            Assert.That(stage.InTheParty, Is.EqualTo("Boots* Rho PAL"));
            Assert.That(stage.Following("rho"), Is.EqualTo("boots 96"));
            Assert.That(stage.Following("pal"), Is.EqualTo("boots 192"));
        }

        [Test]
        public void NothingHappensForTheOneWhoLeads()
        {
            rho.Walk.Errand = new Errand();
            stage.Holds.Take(Holder.Talk, Things.Leader);

            stage.Say("set_party_leader boots");

            Assert.That(rho.Walk.Errand, Is.Not.Null);
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
        }

        [Test]
        public void AloneThereIsNoNextOne()
        {
            PartyStage alone = new PartyStage("Boots").Enter();
            alone.Holds.Take(Holder.Talk, Things.Leader);

            alone.Say("set_party_leader next");

            Assert.That(alone.InTheParty, Is.EqualTo("Boots*"));
            Assert.That(alone.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
        }

        [Test]
        public void WhoeverIsNotInThePartyJoinsFirst()
        {
            PartyStage two = new PartyStage("Boots", "Rho").Enter();

            two.Say("set_party_leader paco");

            Assert.That(two.InTheParty, Is.EqualTo("Boots Rho Paco*"));
            Assert.That(two.InTheLevel, Is.EqualTo("paco boots rho"));
            Assert.That(two.Level.Leader.Place, Is.EqualTo(PartyStage.HOME));
            Assert.That(two.Following("boots"), Is.EqualTo("paco 96"));
        }

        [Test]
        public void AFullPartyKeepsItsLeader()
        {
            stage.Say("set_party_leader paco");

            Assert.That(stage.InTheParty, Is.EqualTo("Boots* Rho PAL"));
            Assert.That(stage.Level.Leader, Is.SameAs(boots));
            Assert.That(stage.Logged, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheNewLeaderIsFree(bool isKept)
        {
            stage.Holds.Take(Holder.Talk, Things.Leader);
            rho.Walk.Errand = new Errand();
            rho.Walk.StandsUntil = 1000;
            rho.Walk.IsKept = isKept;
            rho.Look.Blend = Blend.Adds;

            stage.Say("set_party_leader rho");

            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(rho.Walk.Errand, Is.Null);
            Assert.That(rho.Walk.StandsUntil, Is.Zero);
            Assert.That(rho.Walk.IsKept, Is.EqualTo(isKept));
            Assert.That(rho.Stops, Is.EqualTo(Stops.Box));
            Assert.That(rho.Look.Blend, Is.EqualTo(Blend.Covers));
        }

        [Test]
        public void TheLastLeaderDropsWhatHeWasDoing()
        {
            boots.Walk = new WalkState { IsKept = true, StandsUntil = 1000, Errand = new Errand() };
            int way = stage.Walks.WayBehind(boots);

            stage.Say("set_party_leader rho");
            stage.Tick();

            Assert.That(boots.Walk.IsKept, Is.False);
            Assert.That(boots.Walk.Errand, Is.Null);
            Assert.That(boots.Walk.StandsUntil, Is.Zero);
            Assert.That(boots.Place, Is.EqualTo(rho.Place - BEHIND));
            Assert.That(stage.Walks.WayBehind(rho), Is.EqualTo(way));
        }

        [Test]
        public void EverybodyStaysWhoHeIs()
        {
            EntityKind first = boots.Kind, second = rho.Kind;
            boots.Look.Model = "models/one";
            rho.Look.Model = "models/two";

            stage.Say("set_party_leader rho");

            Assert.That(boots.Kind, Is.SameAs(first));
            Assert.That(rho.Kind, Is.SameAs(second));
            Assert.That(boots.Look.Model, Is.EqualTo("models/one"));
            Assert.That(rho.Look.Model, Is.EqualTo("models/two"));
        }

        [Test]
        public void ANewLeaderWhoLostHisEntityGetsOne()
        {
            stage.Say("AI_GrabEntity rho rho", "AI_DestroyEntity rho", "set_party_leader rho");

            Assert.That(stage.InTheLevel, Is.EqualTo("rho boots pal"));
            Assert.That(stage.Level.Leader.Place, Is.EqualTo(PartyStage.HOME));
        }
    }
}
