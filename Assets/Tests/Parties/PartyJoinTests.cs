using System.Linq;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Who is in the party: section 2 of the spec.</summary>
    public sealed class PartyJoinTests : PartyTestBase
    {
        [Test]
        public void TheFirstOneLeads()
        {
            Assert.That(Members.Join(Party, "boots"), Is.True);
            Assert.That(Members.Join(Party, "rho"), Is.True);

            Assert.That(Names(Party.Members), Is.EqualTo(new[] { "Boots", "Rho" }));
            Assert.That(Party.Leader.Name, Is.EqualTo("Boots"));
            Assert.That(Party.Others, Is.Empty);
        }

        [Test]
        public void WhoIsInItAlreadyJoinsNoSecondTime()
        {
            Join("Boots");
            Join("Rho");

            Assert.That(Members.Join(Party, "BOOTS"), Is.True);
            Assert.That(Names(Party.Members), Is.EqualTo(new[] { "Boots", "Rho" }));
        }

        [Test]
        public void AFullPartyTakesNobody()
        {
            Join("Boots");
            Join("Rho");
            Join("Paco");

            Assert.That(Members.Join(Party, "Grumpos"), Is.False);
            Assert.That(Members.Join(Party, "Rho"), Is.True);
            Assert.That(Members.Lead(Party, "Grumpos"), Is.False);
            Assert.That(Names(Party.Members), Is.EqualTo(new[] { "Boots", "Rho", "Paco" }));
            Assert.That(Party.Leader.Name, Is.EqualTo("Boots"));
        }

        [TestCase("Nobody")]
        [TestCase("Doorman")]
        [TestCase("Copper Kettle")]
        [TestCase("")]
        [TestCase(null)]
        public void OnlyCharactersJoin(string name)
        {
            Assert.That(Members.Meet(Party, name), Is.Null);
            Assert.That(Members.Join(Party, name), Is.False);
            Assert.That(Members.Lead(Party, name), Is.False);
            Assert.That(Party.Everybody, Is.Empty);
            Assert.That(Party.Leader, Is.Null);
        }

        [Test]
        public void WhoIsMetGetsARecordAndIsNotInTheParty()
        {
            Member rho = Members.Meet(Party, "rho");

            Assert.That(rho.Name, Is.EqualTo("Rho"));
            Assert.That(Party.Others, Is.EqualTo(new[] { rho }));
            Assert.That(Party.Members, Is.Empty);
            Assert.That(Members.Meet(Party, "RHO"), Is.SameAs(rho));
            Assert.That(Members.Join(Party, "Rho"), Is.True);
            Assert.That(Party.Members, Is.EqualTo(new[] { rho }));
            Assert.That(Party.Others, Is.Empty);
        }

        [Test]
        public void ANewMemberHasTheWorldSkillsOfTheRecordAndNothingElse()
        {
            Member rho = Members.Meet(Party, "Rho");

            Assert.That(
                rho.WorldSkills.Select(one => (one.Name, one.Level)),
                Is.EquivalentTo(new[] { ("analyze", 2f), ("tractor", 3f) }));
            Assert.That(rho.Worn, Is.Empty);
            Assert.That(rho.Skills, Is.Empty);
        }

        [Test]
        public void InAnEmptyPartyTheFirstOneIsNew()
        {
            Member boots = Members.Meet(Party, "Boots");

            Assert.That(boots.Experience, Is.EqualTo(1));
            Assert.That(boots.Level, Is.EqualTo(1));
            Assert.That(boots.ToldLevel, Is.EqualTo(1));
            Assert.That(boots.Health, Is.EqualTo(100f));
            Assert.That(boots.MostHealth, Is.EqualTo(100f));
        }

        [Test]
        public void ALaterOneIsHalfWayFromThePartysLeastToItsAverage()
        {
            Join("Boots").Experience = 4001;
            Join("Rho").Experience = 9000;
            Members.Meet(Party, "Grumpos").Experience = 1; // Nobody asks those who are not in the party.

            Member paco = Members.Meet(Party, "Paco");
            Assert.That(paco.Experience, Is.EqualTo(5250)); // Of 6500 and 4001.
            Assert.That(paco.Level, Is.EqualTo(3));
            Assert.That(paco.ToldLevel, Is.EqualTo(3));
            Assert.That(paco.Health, Is.EqualTo(300f));
        }

        [Test]
        public void WhoLeavesKeepsEverything()
        {
            Join("Boots");
            Member rho = Join("Rho", 5);
            Wear(rho, "Copper Kettle");

            Members.Leave(Party, "rho");
            Assert.That(Names(Party.Members), Is.EqualTo(new[] { "Boots" }));
            Assert.That(Party.Others, Is.EqualTo(new[] { rho }));

            Members.Join(Party, "Rho");
            Assert.That(Party.At(1), Is.SameAs(rho));
            Assert.That(rho.Level, Is.EqualTo(5));
            Assert.That(rho.Worn.Count, Is.EqualTo(1));
        }

        [Test]
        public void WhenTheLeaderLeavesTheFirstOfTheOthersLeads()
        {
            Join("Boots");
            Join("Rho");
            Join("Paco");
            Members.Lead(Party, "Paco");

            Members.Leave(Party, "Paco");
            Assert.That(Party.Leader.Name, Is.EqualTo("Boots"));
            Members.Leave(Party, "Boots");
            Assert.That(Party.Leader.Name, Is.EqualTo("Rho"));
            Members.Leave(Party, "Rho");
            Assert.That(Party.Leader, Is.Null);
            Assert.That(Party.Others.Count, Is.EqualTo(3));
        }

        [Test]
        public void WhoIsNotInThePartyDoesNotLeaveIt()
        {
            Join("Boots");
            Members.Meet(Party, "Rho");

            Members.Leave(Party, "Rho");
            Members.Leave(Party, "Nobody");
            Assert.That(Names(Party.Members), Is.EqualTo(new[] { "Boots" }));
            Assert.That(Names(Party.Others), Is.EqualTo(new[] { "Rho" }));
        }

        [Test]
        public void TheLeadGoesToAMemberWithoutChangingTheOrder()
        {
            Join("Boots");
            Join("Rho");
            Join("Paco");

            Assert.That(Members.Lead(Party, "rho"), Is.True);
            Assert.That(Party.Leader.Name, Is.EqualTo("Rho"));
            Assert.That(Names(Party.Members), Is.EqualTo(new[] { "Boots", "Rho", "Paco" }));
            Assert.That(Enumerable.Range(-1, 5).Select(place => Party.At(place)?.Name),
                Is.EqualTo(new[] { null, "Rho", "Boots", "Paco", null }));
        }

        [Test]
        public void WhoIsToLeadJoinsFirst()
        {
            Join("Boots");

            Assert.That(Members.Lead(Party, "Rho"), Is.True);
            Assert.That(Party.Leader.Name, Is.EqualTo("Rho"));
            Assert.That(Names(Party.Members), Is.EqualTo(new[] { "Boots", "Rho" }));
        }

        [Test]
        public void TheLeadGoesRound()
        {
            Join("Boots");
            Join("Rho");
            Join("Paco");

            Members.LeadNext(Party);
            Assert.That(Party.Leader.Name, Is.EqualTo("Rho"));
            Members.LeadNext(Party);
            Assert.That(Party.Leader.Name, Is.EqualTo("Paco"));
            Members.LeadNext(Party);
            Assert.That(Party.Leader.Name, Is.EqualTo("Boots"));
        }

        [Test]
        public void WhoLeadsAloneGoesOnLeading()
        {
            Members.LeadNext(Party);
            Assert.That(Party.Leader, Is.Null);

            Member boots = Join("Boots");
            Members.LeadNext(Party);
            Assert.That(Party.Leader, Is.SameAs(boots));
        }

        [Test]
        public void ALevelThatWasGainedOutsideThePartyIsNotToldOnJoining()
        {
            Member rho = Members.Meet(Party, "Rho");
            Members.SetLevel(rho, 7);
            Assert.That(rho.ToldLevel, Is.EqualTo(1));

            Members.Join(Party, "Rho");
            Assert.That(rho.ToldLevel, Is.EqualTo(7));
        }
    }
}
