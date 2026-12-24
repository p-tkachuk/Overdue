using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Using things outside of battles, and battle skills: sections 10 and 11 of the spec.</summary>
    public sealed class ThingUseTests : PartyTestBase
    {
        private const string MORE = @"
#object Crumb
{
	type string ""item""
	effect string ""add_nrg=30""
}
#object Lunch
{
	type string ""item""
	effect string ""add_hp=9999;add_nrg=9999""
}
#object Stone
{
	type string ""item""
	use_target string ""Monster""
	effect string ""add_hp=5""
}
#object Trumpet
{
	type string ""item""
	use_context string ""battle""
	effect string ""add_hp=5""
}
#object Red Book
{
	type string ""item""
	owner string ""rho""
	use_context string ""special""
	use_sequence string ""15:33""
}
#object Blue Book
{
	type string ""item""
	owner string ""boots""
	use_sequence string ""15:34""
}
#object Torn Book
{
	type string ""item""
}
#object Book Skill
{
	type string ""battleskill""
	owner string ""rho""
	use_sequence string ""15:36""
}
";

        private Member rho;

        [SetUp]
        public void Meet()
        {
            Use(new MadeUpData(MadeUpData.RECORDS + MORE));
            rho = Join("Rho", 5);
        }

        [TestCase(500f, Usability.NotNow)]
        [TestCase(499f, Usability.Now)]
        [TestCase(1f, Usability.Now)]
        [TestCase(0f, Usability.NotNow)]
        public void HealthIsForWhoIsAliveAndHurt(float health, Usability usability)
        {
            rho.Health = health;

            Assert.That(Things.CanUse(rho, Records.Find("Ointment")), Is.EqualTo(usability));
        }

        [Test]
        public void NrgIsForACellThatIsNotFull()
        {
            GameRecord crumb = Records.Find("Crumb");
            Assert.That(Things.CanUse(rho, crumb), Is.EqualTo(Usability.NotNow));

            Wear(rho, "Small Cell");
            Assert.That(Things.CanUse(rho, crumb), Is.EqualTo(Usability.NotNow));
            Things.AddNrg(rho, -100f);
            Assert.That(Things.CanUse(rho, crumb), Is.EqualTo(Usability.Now));
        }

        [Test]
        public void OneEffectThatWorksIsEnough()
        {
            Wear(rho, "Small Cell");
            Things.AddNrg(rho, -1f);

            Assert.That(Things.CanUse(rho, Records.Find("Lunch")), Is.EqualTo(Usability.Now));
        }

        [TestCase("Red Book", Usability.Now)]
        [TestCase("Blue Book", Usability.Never)]
        [TestCase("Torn Book", Usability.Never)]
        [TestCase("Book Skill", Usability.Never)]
        [TestCase("Stone", Usability.Never)]
        [TestCase("Trumpet", Usability.Never)]
        [TestCase("Tin Key", Usability.Never)]
        [TestCase("Copper Kettle", Usability.Never)]
        public void OnlySomeThingsAreUsedOutsideOfBattles(string name, Usability usability)
        {
            rho.Health = 50f;

            Assert.That(Things.CanUse(rho, Records.Find(name)), Is.EqualTo(usability));
        }

        [Test]
        public void OneOfAUsedThingIsGone()
        {
            Things.Give(Party, "Ointment", 2);
            rho.Health = 350f;

            Assert.That(Things.Use(Party, rho, "ointment", out string entry), Is.True);
            Assert.That(entry, Is.Null);
            Assert.That(rho.Health, Is.EqualTo(450f));
            Assert.That(Party.Count("Ointment"), Is.EqualTo(1));

            Things.Use(Party, rho, "ointment", out _);
            Assert.That(rho.Health, Is.EqualTo(500f));
            Assert.That(Party.Things, Is.Empty);
        }

        [Test]
        public void WhatDoesNothingIsKept()
        {
            Things.Give(Party, "Ointment");

            Assert.That(Things.Use(Party, rho, "Ointment", out _), Is.False);
            Assert.That(Party.Count("Ointment"), Is.EqualTo(1));
        }

        [Test]
        public void WhatIsNotCarriedIsNotUsed()
        {
            rho.Health = 50f;

            Assert.That(Things.Use(Party, rho, "Ointment", out _), Is.False);
            Assert.That(rho.Health, Is.EqualTo(50f));
        }

        [Test]
        public void ABookGivesTheEntryThatRuns()
        {
            Things.Give(Party, "Red Book");

            Assert.That(Things.Use(Party, rho, "Red Book", out string entry), Is.True);
            Assert.That(entry, Is.EqualTo("15:33"));
            Assert.That(Party.Things, Is.Empty);
        }

        [Test]
        public void EffectsGiveHealthAndNrgAndNothingElse()
        {
            Wear(rho, "Small Cell");
            Things.AddNrg(rho, -90f);
            rho.Health = 100f;

            Assert.That(Things.Affect(rho, Things.Effects("slow=1;add_max_hp=50")), Is.False);
            Assert.That(Things.Affect(rho, Things.Effects("add_nrg=30;hp=5;add_hp=120")), Is.True);
            Assert.That((rho.Health, rho.Nrg, rho.MostHealth), Is.EqualTo((220f, 40f, 500f)));
            Assert.That(Things.Affect(rho, Things.Effects("add_hp=9999;add_nrg=9999")), Is.True);
            Assert.That((rho.Health, rho.Nrg), Is.EqualTo((500f, 100f)));
            Assert.That(Things.Affect(rho, Things.Effects("add_hp=9999;add_nrg=9999")), Is.False);
        }

        // ---- Battle skills

        [Test]
        public void ASkillGoesToItsOwner()
        {
            Join("Boots");
            Assert.That(Members.Learn(Party, "whistle"), Is.True);
            Assert.That(rho.Skills, Is.EqualTo(new[] { "Whistle" }));
            Assert.That(rho.MostBouge, Is.EqualTo(30f));

            Members.Leave(Party, "Rho");
            Members.Learn(Party, "Loud Whistle");
            Members.Learn(Party, "Whistle");
            Assert.That(rho.Skills, Is.EqualTo(new[] { "Whistle", "Loud Whistle", "Whistle" }));
            Assert.That(rho.MostBouge, Is.EqualTo(70f));
        }

        [Test]
        public void WhoHasNoRecordLearnsNothing()
        {
            var party = new Party();

            Assert.That(Members.Learn(party, "Whistle"), Is.False);
            Assert.That(Members.Learn(party, "Nothing Known"), Is.False);
            Assert.That(party.Everybody, Is.Empty);
        }

        [Test]
        public void ASkillIsForgottenOnce()
        {
            Members.Learn(Party, "Whistle");
            Members.Learn(Party, "Loud Whistle");
            Members.Learn(Party, "Loud Whistle");

            Members.Forget(Party, "LOUD Whistle");
            Assert.That(rho.Skills, Is.EqualTo(new[] { "Whistle", "Loud Whistle" }));
            Members.Forget(Party, "Loud Whistle");
            Assert.That(rho.MostBouge, Is.EqualTo(30f));
            Members.Forget(Party, "Whistle");
            Assert.That(rho.MostBouge, Is.EqualTo(0f));
        }

        [Test]
        public void WhoIsNotInThePartyForgetsNothing()
        {
            Members.Learn(Party, "Whistle");
            Members.Leave(Party, "Rho");

            Members.Forget(Party, "Whistle");
            Assert.That(rho.Skills.Count, Is.EqualTo(1));
        }
    }
}
