using System;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Shields and health, as a member goes into a battle and as he comes out of it.</summary>
    public sealed class FighterShieldTests
    {
        private FighterStage stage;

        [SetUp]
        public void SetUp() => stage = new FighterStage();

        [Test]
        public void AShieldIsHealthForNrg()
        {
            Fighter fighter = Begin(700f, 30f, 12);
            Assert.That(Figures(fighter), Is.EqualTo("820/1120, 18/38, 12"));
            Assert.That((fighter.ToldHealth, fighter.ToldNrg), Is.EqualTo((820f, 18f)));
        }

        [TestCase(5f, 12, "750/1050, 0/45, 5")]
        [TestCase(5.9f, 12, "750/1050, 0.9/45, 5")]
        [TestCase(0f, 12, "700/1000, 0/50, 0")]
        [TestCase(0.5f, 12, "700/1000, 0.5/50, 0")]
        [TestCase(30f, 0, "700/1000, 30/50, 0")]
        public void ThereAreAsManyAsTheCellPaysFor(float nrg, int shields, string figures) =>
            Assert.That(Figures(Begin(700f, nrg, shields)), Is.EqualTo(figures));

        [TestCase(0, "700/1000, 50/50, 0")]
        [TestCase(12, "820/1120, 38/38, 12")]
        public void MoreNrgThanTheMostIsLost(int shields, string figures) =>
            Assert.That(Figures(Begin(700f, 80f, shields)), Is.EqualTo(figures));

        [Test]
        public void HealthAboveTheMostIsLostUnderShields()
        {
            Assert.That(Figures(Begin(1300f, 30f, 12)), Is.EqualTo("1120/1120, 18/38, 12"));
            Assert.That(Figures(Begin(1300f, 30f, 0)), Is.EqualTo("1300/1000, 30/50, 0"));
        }

        [TestCase(1300f, 0, "1000/1000, 30/50, 0")]
        [TestCase(1300f, 12, "1120/1120, 18/38, 12")]
        [TestCase(700f, 0, "700/1000, 30/50, 0")]
        [TestCase(700f, 12, "820/1120, 18/38, 12")]
        public void WhenBattlesAreMendedItIsLostWithoutShieldsToo(float health, int shields, string figures)
        {
            stage.Choices.MendsBattles = true;
            Fighter fighter = Begin(health, 30f, shields);
            Assert.That(Figures(fighter), Is.EqualTo(figures));
            Assert.That(fighter.ToldHealth, Is.EqualTo(fighter.Member.Health));
        }

        [Test]
        public void ABattleWithoutHarmLeavesEverythingAsItWas()
        {
            Fighter fighter = Begin(700f, 30f, 12);
            stage.Fighters.Release(fighter);
            Assert.That(Figures(fighter), Is.EqualTo("820/1000, 30/50, 12"));
        }

        // Harm goes to the shields first, that which was there before the battle too.
        [TestCase(1000f, 120f, "1000/1000, 30/50, 12")]
        [TestCase(1000f, 121f, "999/1000, 30/50, 12")]
        [TestCase(1000f, 121.6f, "999/1000, 30/50, 12")]
        [TestCase(1000f, 500f, "620/1000, 30/50, 12")]
        [TestCase(700f, 100f, "720/1000, 30/50, 12")]
        [TestCase(1000f, 1120f, "1/1000, 30/50, 12")]
        public void TheShieldsTakeTheHarmFirst(float health, float harm, string figures)
        {
            Fighter fighter = Begin(health, 30f, 12);
            stage.Blows.Hurt(fighter, harm);
            stage.Fighters.Release(fighter);
            Assert.That(Figures(fighter), Is.EqualTo(figures));
        }

        [Test]
        public void SpentNrgIsNotGivenBack()
        {
            Fighter fighter = Begin(1000f, 30f, 12);
            fighter.Member.Nrg = 3f;
            stage.Fighters.Release(fighter);
            Assert.That(Figures(fighter), Is.EqualTo("1000/1000, 15/50, 12"));
        }

        [TestCase(0f, "1/1000, 30/50, 0")]
        [TestCase(0.4f, "1/1000, 30/50, 0")]
        [TestCase(37.5f, "37.5/1000, 30/50, 0")]
        public void NobodyComesOutOfABattleDead(float left, string figures)
        {
            Fighter fighter = Begin(1000f, 30f, 0);
            fighter.Member.Health = left;
            stage.Fighters.Release(fighter);
            Assert.That(Figures(fighter), Is.EqualTo(figures));
        }

        [Test]
        public void TheBougeIsGone()
        {
            Fighter fighter = Begin(1000f, 30f, 12);
            (fighter.Member.Bouge, fighter.Member.MostBouge) = (20f, 45f);
            stage.Fighters.Release(fighter);
            Assert.That((fighter.Member.Bouge, fighter.Member.MostBouge), Is.EqualTo((0f, 45f)));
        }

        [Test]
        public void TheBougeOfAMemberWhoComesStays()
        {
            Member member = stage.Member("Rho", 10);
            member.Bouge = 7f;
            stage.Fighters.Of(member, 1);
            Assert.That(member.Bouge, Is.EqualTo(7f));
        }

        // Rho at level 10, so with up to 1,000 health, and with a cell of up to 50 NRG.
        private Fighter Begin(float health, float nrg, int shields)
        {
            Member member = stage.Member("Rho", 10);
            (member.Health, member.Nrg, member.MostNrg) = (health, nrg, 50f);
            (member.Shields, member.MostShields) = (shields, 20);
            return stage.Fighters.Of(member, 1);
        }

        private static string Figures(Fighter fighter)
        {
            Member member = fighter.Member;
            FormattableString health = $"{member.Health:0.#}/{member.MostHealth:0.#}";
            FormattableString nrg = $"{member.Nrg:0.#}/{member.MostNrg:0.#}";
            return $"{FormattableString.Invariant(health)}, {FormattableString.Invariant(nrg)}, {member.Shields}";
        }
    }
}
