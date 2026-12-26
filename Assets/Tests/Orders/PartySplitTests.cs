using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Several parties in one level.</summary>
    public sealed class PartySplitTests
    {
        private static readonly Vector3 BEHIND = new Vector3(96f, 0f, 0f);
        private static readonly Vector3 POINT = new Vector3(-500f, 60f, 70f);

        private PartyStage stage;
        private Entity boots;

        [SetUp]
        public void Begin()
        {
            stage = new PartyStage("Boots", "Rho").Enter();
            boots = stage.Who("boots");
        }

        [Test]
        public void ANewPartyWaitsWhereItIsMade()
        {
            stage.Say("create_party 1 paco pal");
            stage.Tick();

            WaitingParty made = stage.Party.Waiting.Single();
            Assert.That(made.Number, Is.EqualTo(1));
            Assert.That(made.Members, Is.EqualTo(new[] { "Paco", "PAL" }));
            Assert.That(made.Leader, Is.EqualTo("Paco"));
            Assert.That(made.Place, Is.EqualTo(PartyStage.HOME));
            Assert.That(stage.Who("paco").Stops, Is.EqualTo(Stops.Nothing));
            Assert.That(stage.Following("paco"), Is.EqualTo("-"));
            Assert.That(stage.Following("pal"), Is.EqualTo("paco 96"));
            Assert.That(stage.Party.Number, Is.Zero);
            Assert.That(stage.InTheParty, Is.EqualTo("Boots* Rho"));
            Assert.That(stage.InTheLevel, Is.EqualTo("boots rho -"));
            Assert.That(stage.Party.Others.Select(one => one.Name), Is.EquivalentTo(new[] { "Paco", "PAL" }));
        }

        [TestCase("create_party 0 pal")]
        [TestCase("create_party 1 pal")]
        [TestCase("create_party 8 pal")]
        [TestCase("create_party -1 pal")]
        [TestCase("create_party 2")]
        [TestCase("create_party 2 nobody")]
        [TestCase("set_party_members 8 pal")]
        [TestCase("set_party_members 0 nothing$")]
        public void OnlyANumberWithoutAPartyAndKnownNamesMakeOne(string line)
        {
            stage.Say("create_party 1 paco");
            int count = stage.Level.Entities.Count;

            stage.Say(line);

            Assert.That(stage.Party.Waiting.Single().Members, Is.EqualTo(new[] { "Paco" }));
            Assert.That(stage.InTheParty, Is.EqualTo("Boots* Rho"));
            Assert.That(stage.Level.Entities.Count, Is.EqualTo(count));
        }

        [Test]
        public void AnEmptyNameIsPassedOver()
        {
            stage.Texts["last$"] = "Pal";

            stage.Say("create_party 1 first$ paco last$");

            Assert.That(stage.Party.Waiting.Single().Members, Is.EqualTo(new[] { "Paco", "PAL" }));
        }

        [Test]
        public void ThePartiesThatWaitAreInTheOrderOfTheirNumbers()
        {
            stage.Say("create_party 2 paco", "create_party 1 pal", "operate_on_party 2");

            Assert.That(stage.Party.Waiting.Select(one => one.Number), Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void ThePlayerGoesOverToAnotherParty()
        {
            stage.Say("create_party 1 paco pal", "move_party_to_point 1 -500 60 70");
            stage.Tick();
            boots.PutAt(PartyStage.HOME, new Vector3(0f, 30f, 0f));
            boots.Velocity = Vector3.One;
            int hisWay = stage.Walks.WayBehind(boots), otherWay = stage.Walks.WayBehind(stage.Who("paco"));
            stage.Holds.Take(Holder.Talk, Things.Leader);

            stage.Say("operate_on_party 1");
            stage.Tick();

            Assert.That(stage.Party.Number, Is.EqualTo(1));
            Assert.That(stage.InTheParty, Is.EqualTo("Paco* PAL"));
            Assert.That(stage.InTheLevel, Is.EqualTo("paco pal -"));
            Assert.That(stage.Level.Leader.Place, Is.EqualTo(POINT));
            Assert.That(stage.Level.Leader.Stops, Is.EqualTo(Stops.Box));
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(stage.Following("pal"), Is.EqualTo("paco 96"));
            Assert.That(stage.Walks.WayBehind(stage.Who("paco")), Is.EqualTo(otherWay));

            WaitingParty left = stage.Party.Waiting.Single();
            Assert.That(left.Number, Is.Zero);
            Assert.That(left.Members, Is.EqualTo(new[] { "Boots", "Rho" }));
            Assert.That(left.Leader, Is.EqualTo("Boots"));
            Assert.That(left.Place, Is.EqualTo(PartyStage.HOME));
            Assert.That(left.Yaw, Is.EqualTo(30f));
            Assert.That(boots.Stops, Is.EqualTo(Stops.Nothing));
            Assert.That(boots.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(stage.Following("rho"), Is.EqualTo("boots 96"));
            Assert.That(stage.Walks.WayBehind(boots), Is.EqualTo(hisWay));
        }

        [Test]
        public void ThePlayerComesBackToTheOneWhoLedAndToTheSameOrder()
        {
            stage.Say("set_party_leader rho", "create_party 1 paco", "operate_on_party 1", "operate_on_party 0");

            Assert.That(stage.InTheParty, Is.EqualTo("Boots Rho*"));
            Assert.That(stage.InTheLevel, Is.EqualTo("rho boots -"));
            Assert.That(stage.Who("rho").Stops, Is.EqualTo(Stops.Box));
            Assert.That(stage.Party.Waiting.Single().Number, Is.EqualTo(1));
        }

        [TestCase("operate_on_party 0", 0)]
        [TestCase("operate_on_party 2", 1)]
        [TestCase("operate_on_party 8", 1)]
        [TestCase("operate_on_party -1", 1)]
        public void ItStaysForANumberWithoutPeople(string line, int logged)
        {
            stage.Say(line);

            Assert.That(stage.Party.Number, Is.Zero);
            Assert.That(stage.InTheParty, Is.EqualTo("Boots* Rho"));
            Assert.That(stage.InTheLevel, Is.EqualTo("boots rho -"));
            Assert.That(stage.Party.Waiting, Is.Empty);
            Assert.That(stage.Logged, Has.Count.EqualTo(logged));
        }

        [Test]
        public void ToTheFirstPartyItGoesWithoutPeopleToo()
        {
            var second = new PartyStage("Paco") { Party = { Number = 1 } };
            second.Enter();

            second.Say("operate_on_party 0");
            Assert.That(second.Party.Number, Is.Zero);
            Assert.That(second.Party.Waiting.Single().Number, Is.EqualTo(1));
            Assert.That(second.InTheLevel, Is.EqualTo("- - -"));

            // From a party without people nobody goes anywhere.
            second.Say("operate_on_party 1");
            Assert.That(second.Party.Number, Is.Zero);
        }

        [TestCase(Things.None, 1)]
        [TestCase(Things.Pointer, 1)]
        [TestCase(Things.Leader, 0)]
        [TestCase(Things.Keys, 0)]
        [TestCase(Things.View, 0)]
        public void OnlyWhileThePlayerWalksHeChanges(Things held, int number)
        {
            stage.Say("create_party 1 paco");
            stage.Holds.Take(Holder.Scene, held);

            stage.Say("activate_party 1");

            Assert.That(stage.Party.Number, Is.EqualTo(number));
            Assert.That(stage.Said, Is.EqualTo(number == 1 ? new[] { "view zips" } : new string[0]));
            Assert.That(stage.Logged, Is.Empty);
        }

        [TestCase("activate_party 0", 1)]
        [TestCase("activate_party 3", 0)]
        [TestCase("operate_on_party 1", 0)]
        public void TheViewIsBehindThePartyThatIsPlayedAtOnce(string line, int zips)
        {
            stage.Say("create_party 1 paco", line);

            Assert.That(stage.Said, Has.Count.EqualTo(zips));
        }

        [Test]
        public void ThePartyThatIsPlayedGetsOtherPeople()
        {
            Entity rho = stage.Who("rho");
            rho.PutAt(rho.Place, new Vector3(0f, 90f, 0f));
            stage.Holds.Take(Holder.Talk, Things.Leader);

            stage.Say("set_party_members 0 rho paco");

            Assert.That(stage.InTheParty, Is.EqualTo("Rho* Paco"));
            Assert.That(stage.InTheLevel, Is.EqualTo("rho paco -"));
            Assert.That(stage.Level.Leader, Is.SameAs(rho));
            Assert.That(rho.Place, Is.EqualTo(PartyStage.HOME));
            Assert.That(rho.Angles.Y, Is.EqualTo(90f));
            Assert.That(rho.Stops, Is.EqualTo(Stops.Box));
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(boots.Stops, Is.EqualTo(Stops.Box));
            Assert.That(stage.Following("boots"), Is.EqualTo("-"));
            Assert.That(boots.Place, Is.EqualTo(PartyStage.HOME));
            Assert.That(stage.InNumbers(), Is.EqualTo("paco rho"));
            Assert.That(stage.Party.Find("Boots").Place, Is.EqualTo(PartyStage.HOME));
        }

        [Test]
        public void ItsPeopleFollowOnANewWay()
        {
            int before = stage.Walks.WayBehind(boots);

            stage.Say("set_party_members 0 boots rho");
            stage.Tick();

            Assert.That(stage.Following("rho"), Is.EqualTo("boots 96"));
            Assert.That(stage.Walks.WayBehind(boots), Is.Not.EqualTo(before));
        }

        [Test]
        public void TheSameLeaderStaysHeld()
        {
            stage.Holds.Take(Holder.Talk, Things.Leader);

            stage.Say("set_party_members 0 boots");

            Assert.That(stage.InTheParty, Is.EqualTo("Boots*"));
            Assert.That(stage.Level.Leader, Is.SameAs(boots));
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
        }

        [Test]
        public void APartyThatWaitsGetsOtherPeople()
        {
            stage.Say("create_party 1 paco pal", "move_party_to_point 1 -500 60 70");
            stage.Say("set_party_members 1 stiletto pal");

            WaitingParty waiting = stage.Party.Waiting.Single();
            Assert.That(waiting.Members, Is.EqualTo(new[] { "Stiletto", "PAL" }));
            Assert.That(waiting.Leader, Is.EqualTo("Stiletto"));
            Assert.That(waiting.Place, Is.EqualTo(POINT));
            Assert.That(stage.Who("stiletto").Place, Is.EqualTo(POINT));
            Assert.That(stage.Who("stiletto").Stops, Is.EqualTo(Stops.Nothing));
            Assert.That(stage.Following("pal"), Is.EqualTo("stiletto 96"));
            Assert.That(stage.Who("paco").Stops, Is.EqualTo(Stops.Box));
            Assert.That(stage.InTheLevel, Is.EqualTo("boots rho -"));
        }

        [Test]
        public void WhereNobodyWaitsThoseAreANewParty()
        {
            stage.Say("set_party_members 3 paco");

            Assert.That(stage.Party.Waiting.Single().Number, Is.EqualTo(3));
            Assert.That(stage.Party.Number, Is.Zero);
        }

        [Test]
        public void AllOfThePartyArePutAtAPoint()
        {
            int before = stage.Walks.WayBehind(boots);
            boots.PutAt(PartyStage.HOME, new Vector3(0f, 30f, 0f));

            stage.Say("move_party_to_point 0 -500 60 70");

            foreach (Entity one in new[] { boots, stage.Who("rho") })
            {
                Assert.That(one.Place, Is.EqualTo(POINT));
                Assert.That(one.PlaceBefore, Is.EqualTo(POINT));
            }

            Assert.That(boots.Angles.Y, Is.EqualTo(30f));
            stage.Tick();
            Assert.That(stage.Who("rho").Place, Is.Not.EqualTo(POINT));
            Assert.That(stage.Walks.WayBehind(boots), Is.Not.EqualTo(before));
        }

        [Test]
        public void SoAreThoseOfAPartyThatWaits()
        {
            stage.Say("create_party 1 paco pal", "move_party_to_point 1 -500 60 70");
            Assert.That(stage.Party.Waiting.Single().Place, Is.EqualTo(POINT));
            Assert.That(stage.Who("pal").Place, Is.EqualTo(POINT));
            Assert.That(boots.Place, Is.EqualTo(PartyStage.HOME));

            stage.Tick();
            Assert.That(stage.Who("pal").Place, Is.EqualTo(POINT - BEHIND));
        }

        [TestCase("move_party_to_point 2 1 2 3")]
        [TestCase("move_party_to_point 0 1 2")]
        public void WithoutPeopleOrAPointNobodyMoves(string line)
        {
            stage.Say(line);

            Assert.That(boots.Place, Is.EqualTo(PartyStage.HOME));
        }

        [Test]
        public void AsTheLevelIsLeftThereIsOnePartyAgain()
        {
            stage.Say("set_party_leader rho", "create_party 1 paco", "operate_on_party 1");
            stage.Say("move_party_to_point 1 -500 60 70");

            stage.Leave();

            Assert.That(stage.Party.Number, Is.Zero);
            Assert.That(stage.Party.Waiting, Is.Empty);
            Assert.That(stage.InTheParty, Is.EqualTo("Boots Rho*"));
            Assert.That(stage.Party.Others.Select(one => one.Name), Is.EqualTo(new[] { "Paco" }));
            Assert.That(stage.Party.Find("Boots").Place, Is.EqualTo(PartyStage.HOME));
            Assert.That(stage.Party.Find("Paco").Place, Is.EqualTo(POINT));
        }

        [Test]
        public void WhoeverStillWaitsAsTheLevelIsLeftIsForgottenToo()
        {
            stage.Say("create_party 1 paco", "move_party_to_point 1 -500 60 70");

            stage.Leave();

            Assert.That(stage.Party.Waiting, Is.Empty);
            Assert.That(stage.Party.Find("Paco").Place, Is.EqualTo(POINT));
        }
    }
}
