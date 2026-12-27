using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;

namespace Overdue.Tests
{
    /// <summary>A whole blow: whether it lands, what it does, and what it does to somebody who reels.</summary>
    public sealed class BlowStrikeTests
    {
        private const string LAST = "func_lastbattledamage";
        private const int SEED = 11;

        // The least that Boots does at level 10.
        private const float BOOTS = 228.1f;

        private FighterStage stage;
        private Dice mirror;

        [SetUp]
        public void SetUp()
        {
            stage = new FighterStage(SEED);
            mirror = new Dice(SEED);
        }

        [Test]
        public void TheDiceAreThrownForLandingAndThenForTheHarm()
        {
            Fighter by = stage.Fighter("Democratus", 10);
            Fighter at = stage.Monster(10);
            float least = 207.3637f * 0.6f;
            int landed = 0;
            for (int blow = 0; blow < 300; blow++)
            {
                BlowResult result = stage.Blows.Strike(stage.Story, by, at, stage.Blow());
                bool lands = mirror.Share() < 0.675f;
                Assert.That(result.HasLanded, Is.EqualTo(lands), $"blow {blow}");
                int harm = lands ? (int)(least * (1f + 0.15f * mirror.Share())) : 0;
                Assert.That(result.Damage, Is.EqualTo(harm).Within(1), $"blow {blow}");
                landed += lands ? 1 : 0;
            }

            Assert.That(landed, Is.InRange(170, 235));
        }

        [Test]
        public void HealthIsLeftToWhoAsks()
        {
            Fighter at = stage.Monster(10);
            float before = at.Member.Health;
            Strike(at, "nevermiss=1");
            Assert.That(at.Member.Health, Is.EqualTo(before));
        }

        [Test]
        public void OneThatNeverMissesThrowsNoDiceForIt()
        {
            Fighter at = stage.Monster(10, "tobehit_multiplier 0");
            for (int blow = 0; blow < 20; blow++)
            {
                AssertLanded(Strike(at, "nevermiss=1;burn=1"), BOOTS);
            }
        }

        [Test]
        public void TheHarmIsCutToAWholeNumberAndKeptWithItsFraction()
        {
            BlowResult result = Strike(stage.Monster(10), "nevermiss=1");
            double kept = stage.Story.Variables.Number(LAST);
            Assert.That(kept, Is.EqualTo(BOOTS * (1f + 0.15f * mirror.Share())).Within(0.1));
            Assert.That(result.Damage, Is.EqualTo((int)kept));
            Assert.That(kept % 1.0, Is.Not.Zero);
        }

        [Test]
        public void OneThatMissesChangesNothingThatIsKept()
        {
            stage.Story.Variables.Set(LAST, 7.0);
            BlowResult result = Strike(stage.Monster(10, "tobehit_multiplier 0"), "burn=1");
            Assert.That((result.HasLanded, result.Damage), Is.EqualTo((false, 0)));
            Assert.That(stage.Story.Variables.Number(LAST), Is.EqualTo(7.0));
        }

        [Test]
        public void OneThatIsNotMeantToHurtLandsAsOthersDo()
        {
            stage.Story.Variables.Set(LAST, 7.0);
            Fighter at = stage.Monster(10);
            BlowResult result = Strike(at, "nevermiss=1;nodamage=1");
            Assert.That((result.HasLanded, result.Damage), Is.EqualTo((true, 0)));
            Assert.That(stage.Story.Variables.Number(LAST), Is.Zero);
            mirror.Share();
            AssertLanded(Strike(at, "nevermiss=1"), BOOTS);
            Assert.That(Strike(stage.Monster(10, "tobehit_multiplier 0"), "nodamage=1").HasLanded, Is.False);
        }

        [Test]
        public void ATauntOnlyLands()
        {
            stage.Story.Variables.Set(LAST, 7.0);
            Fighter at = stage.Monster(10, "tobehit_multiplier 0", "effect invulnerable=1;color_stun=1");
            BlowResult result = Strike(at, "taunt=1");
            Assert.That((result.HasLanded, result.Damage), Is.EqualTo((true, 0)));
            Assert.That(stage.Effects.Asked.Skip(2), Is.Empty);
            Assert.That(at.Effects, Has.Count.EqualTo(2));
            Assert.That(stage.Story.Variables.Number(LAST), Is.EqualTo(7.0));
        }

        // Only one that never misses reaches him, and it does nothing to him either. No dice are thrown for either.
        [TestCase("", false)]
        [TestCase("burn=1", false)]
        [TestCase("nevermiss=1", true)]
        [TestCase("nevermiss=1;burn=1", true)]
        public void NothingHurtsOneWhoCannotBeHurt(string effects, bool lands)
        {
            stage.Story.Variables.Set(LAST, 7.0);
            Fighter at = stage.Monster(10, "tobehit_min 1", "effect invulnerable=1");
            BlowResult result = Strike(at, effects);
            Assert.That((result.HasLanded, result.Damage), Is.EqualTo((lands, 0)));
            Assert.That(stage.Story.Variables.Number(LAST), Is.EqualTo(7.0));
            AssertLanded(Strike(stage.Monster(10), "nevermiss=1"), BOOTS);
        }

        [Test]
        public void OneWhomNoBlowHurtsIsHitWithoutHarm()
        {
            BlowResult result = Strike(stage.Monster(10, "hurt_beat 0"), "nevermiss=1");
            Assert.That((result.HasLanded, result.Damage), Is.EqualTo((true, 0)));
        }

        [Test]
        public void APlainBlowEndsReelingBeforeItHurts()
        {
            Fighter at = Reeling();
            BlowResult result = stage.Blows.Strike(
                stage.Story, stage.Fighter("Boots", 10), at, stage.Blow("", 10000f));
            mirror.Share();
            AssertLanded(result, BOOTS);
            Assert.That(at.Effects, Is.Empty);
        }

        [Test]
        public void ABlowWithEffectsHurtsOneWhoReelsTwiceAndEndsIt()
        {
            Fighter at = Reeling();
            AssertLanded(Strike(at, "nevermiss=1;burn=1"), BOOTS * 2f);
            Assert.That(at.Effects, Is.Empty);
            AssertLanded(Strike(at, "nevermiss=1;burn=1"), BOOTS);
        }

        [Test]
        public void ABlowThatMissesEndsReelingToo()
        {
            Fighter at = stage.Monster(10, "tobehit_multiplier 0", "effect color_stun=1");
            Assert.That(Strike(at, "burn=1").HasLanded, Is.False);
            Assert.That(at.Effects, Is.Empty);
        }

        [Test]
        public void OneThatMakesHimReelPutsAllItsEffectsOnHim()
        {
            Fighter at = stage.Monster(10);
            AssertLanded(Strike(at, "color_stun=1;nevermiss=1;yammer=30"), BOOTS * 2f);
            Assert.That(stage.Effects.Asked.Last(), Is.EqualTo("put color_stun,nevermiss,yammer"));
            Assert.That(at.Effects.All(one => !one.Lasts));
        }

        [Test]
        public void OneThatMakesHimReelDoesSoWithoutLanding()
        {
            Fighter at = stage.Monster(10, "effect invulnerable=1");
            Assert.That(Strike(at, "color_stun=1").HasLanded, Is.False);
            Assert.That(at.Effects.Any(one => one.Name == "color_stun"));
        }

        [Test]
        public void ReelingAgainDoublesOnceMore()
        {
            AssertLanded(Strike(Reeling(), "color_stun=1;nevermiss=1"), BOOTS * 4f);
        }

        [Test]
        public void AFactorOfTheBlowIsInIt()
        {
            Fighter by = stage.Fighter("Boots", 10);
            BlowResult result = stage.Blows.Strike(
                stage.Story, by, stage.Monster(10), stage.Blow("nevermiss=1", 1f, 4f));
            AssertLanded(result, BOOTS * 4f);
        }

        private Fighter Reeling() => stage.Monster(10, "effect color_stun=1");

        private BlowResult Strike(Fighter at, string effects) =>
            stage.Blows.Strike(stage.Story, stage.Fighter("Boots", 10), at, stage.Blow(effects));

        private void AssertLanded(BlowResult result, float least)
        {
            Assert.That(result.HasLanded);
            float harm = least * (1f + 0.15f * mirror.Share());
            Assert.That(result.Damage, Is.EqualTo((int)harm).Within(1));
        }
    }
}
