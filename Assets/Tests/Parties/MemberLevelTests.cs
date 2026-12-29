using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Levels and the figures that come with them: sections 3 and 4 of the spec.</summary>
    public sealed class MemberLevelTests : PartyTestBase
    {
        [TestCase(1f, 0)]
        [TestCase(2f, 1000)]
        [TestCase(3f, 3000)]
        [TestCase(10f, 45000)]
        [TestCase(99f, 4851000)]
        [TestCase(2.5f, 2000)]
        [TestCase(4.25f, 7000)]
        public void ALevelTakesSoMuchExperience(float level, int experience)
        {
            Assert.That(Members.ExperienceAt(level), Is.EqualTo(experience));
        }

        [TestCase(0, 1)]
        [TestCase(999, 1)]
        [TestCase(1000, 2)]
        [TestCase(2999, 2)]
        [TestCase(3000, 3)]
        [TestCase(44999, 9)]
        [TestCase(4851000, 99)]
        [TestCase(900000000, 99)]
        public void ExperienceGivesALevel(int experience, int level)
        {
            Assert.That(Members.LevelAt(experience), Is.EqualTo(level));
        }

        [Test]
        public void ExperienceBringsLevelsThatNobodyHasBeenToldOf()
        {
            Member boots = Join("Boots");

            Members.Gain(boots, 2998);
            Assert.That(boots.Level, Is.EqualTo(2));
            Members.Gain(boots, 1);
            Assert.That(boots.Experience, Is.EqualTo(3000));
            Assert.That(boots.Level, Is.EqualTo(3));
            Assert.That(boots.MostHealth, Is.EqualTo(300f));
            Assert.That(boots.ToldLevel, Is.EqualTo(1));
        }

        [TestCase(12)]
        [TestCase(2)]
        public void ALevelCanBeSet(int level)
        {
            Member boots = Join("Boots", 5);

            Members.SetLevel(boots, level);
            Assert.That(boots.Level, Is.EqualTo(level));
            Assert.That(boots.Experience, Is.EqualTo(500 * level * (level - 1)));
            Assert.That(boots.MostHealth, Is.EqualTo(100f * level));
        }

        [Test]
        public void TheSameLevelChangesNothing()
        {
            Member boots = Join("Boots", 5);
            Members.Gain(boots, 77);
            boots.Health = 0f;

            Members.SetLevel(boots, 5);
            Assert.That((boots.Experience, boots.Level, boots.Health), Is.EqualTo((10077, 5, 0f)));
        }

        [Test]
        public void EverybodyIsRaisedToALevel()
        {
            Member boots = Join("Boots", 2);
            Member rho = Join("Rho", 6);
            Member paco = Members.Meet(Party, "Paco");
            Members.SetLevel(paco, 1);

            Members.RaiseAll(Party, 4.5f);
            var all = new[] { boots, rho, paco };
            Assert.That(all.Select(one => one.Experience), Is.EqualTo(new[] { 8000, 15000, 8000 }));
            Assert.That(all.Select(one => one.Level), Is.EqualTo(new[] { 4, 6, 4 }));
            Assert.That(paco.MostHealth, Is.EqualTo(400f));
        }

        [Test]
        public void WhoHasALevelAlreadyIsNotTouched()
        {
            Member boots = Join("Boots", 6);
            boots.Health = 9000f;
            Member rho = Join("Rho", 4);
            rho.Health = 0f;

            Members.RaiseAll(Party, 4f);
            Assert.That((boots.Experience, boots.Health), Is.EqualTo((15000, 9000f)));
            Assert.That((rho.Experience, rho.Health), Is.EqualTo((6000, 0f)));
        }

        [Test]
        public void HealthLiesAsFarBelowTheMostAsBefore()
        {
            Member boots = Join("Boots", 3);
            boots.Health = 260f;

            Members.SetLevel(boots, 5);
            Assert.That(boots.Health, Is.EqualTo(460f));
            Members.SetLevel(boots, 1);
            Assert.That(boots.Health, Is.EqualTo(60f));
        }

        [Test]
        public void OneHealthIsLeft()
        {
            Member boots = Join("Boots", 3);
            boots.Health = 20f;

            Members.SetLevel(boots, 1);
            Assert.That(boots.Health, Is.EqualTo(1f));

            boots.Health = 0f;
            Members.WorkOut(boots);
            Assert.That(boots.Health, Is.EqualTo(1f));
        }

        [Test]
        public void MoreHealthThanTheMostIsCutOff()
        {
            Member boots = Join("Boots", 2);
            boots.Health = 900f;

            Members.WorkOut(boots);
            Assert.That(boots.Health, Is.EqualTo(200f));
        }

        [TestCase(900f, 200f)]
        [TestCase(200f, 200f)]
        [TestCase(130.5f, 130.5f)]
        [TestCase(0f, 1f)]
        public void NobodyKeepsMoreHealthThanTheMost(float given, float left)
        {
            Member boots = Join("Boots", 2);
            Member paco = Members.Meet(Party, "Paco");
            Members.SetLevel(paco, 2);
            (boots.Health, paco.Health) = (given, given);

            Members.Limit(Party);
            Assert.That((boots.Health, paco.Health), Is.EqualTo((left, left)));
        }

        [TestCase(80f, 50f)]
        [TestCase(20.5f, 20.5f)]
        [TestCase(-3f, 0f)]
        public void NobodyKeepsMoreNrgThanTheMost(float given, float left)
        {
            Member boots = Join("Boots", 2);
            (boots.Nrg, boots.MostNrg) = (given, 50f);

            Members.Limit(Party);
            Assert.That(boots.Nrg, Is.EqualTo(left));
        }

        [Test]
        public void WithoutAPartyNobodyIsLimited() => Members.Limit(null);

        [TestCase("Rho", 1, 40, 20, 10)]
        [TestCase("rho", 2, 42, 21, 10)]
        [TestCase("Rho", 3, 44, 22, 11)]
        [TestCase("Rho", 39, 116, 58, 29)]
        [TestCase("Rho", 40, 118, 59, 30)]
        [TestCase("Rho", 79, 196, 98, 50)]
        [TestCase("Boots", 10, 20, 21, 22)]
        [TestCase("Grumpos", 1, 21, 22, 23)]
        [TestCase("Pal", 1, 31, 32, 33)]
        [TestCase("Democratus", 1, 51, 52, 53)]
        [TestCase("Stiletto", 1, 61, 62, 63)]
        [TestCase("Paco", 1, 71, 72, 73)]
        [TestCase("Angry Pigeon", 40, 200, 201, 202)]
        public void AttributesGoStraightFromLevelToLevel(string name, int level, int might, int agility, int wisdom)
        {
            Assert.That(Figures(Members.AttributesAt(name, level)), Is.EqualTo(new float[] { might, agility, wisdom }));
        }

        [Test]
        public void AMemberHasTheAttributesOfTheLevel()
        {
            Member rho = Join("Rho", 3);

            Assert.That(Figures(rho.Attributes), Is.EqualTo(new[] { 44f, 22f, 11f }));
        }

        [Test]
        public void WithoutTheTableThereAreNoAttributes()
        {
            Use(new MadeUpData { AttributeTable = Array.Empty<byte>() });

            Assert.That(Figures(Members.AttributesAt("Rho", 9)), Is.EqualTo(new[] { 0f, 0f, 0f }));
            Assert.That(Join("Rho", 9).MostHealth, Is.EqualTo(900f));
        }

        private static float[] Figures(Attributes found) => new[] { found.Might, found.Agility, found.Wisdom };
    }
}
