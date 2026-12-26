using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What a spell puts on somebody.</summary>
    public sealed class SpellEffectTests : SpellTestBase
    {
        private const int DRAWS = 3000;

        // By how much the least of so many draws can be above the least that there is.
        private const float NEAR = 1.003f;

        // Makes the amounts so large that rounding does not count.
        private const float LARGE = 1000f;

        private static readonly GameRecord NOBODY = null;

        [TestCase(3, 24f)]
        [TestCase(20, 560f)]
        [TestCase(100, 1076f)]
        [TestCase(500, 1890f)]
        [TestCase(900, 4000f)]
        [TestCase(2000, 6890f)]
        public void TheAmountBeginsWithTheHealthOfAMonsterOfTheGradesLevel(int strength, float amount) =>
            Begins(Least(3, strength, NOBODY), amount);

        [TestCase(2, 24f)]
        [TestCase(60, 818f)]
        [TestCase(700, 2945f)]
        [TestCase(5500, 8725f)]
        public void WithinAGradeItGrowsEvenly(int strength, float amount) =>
            Begins(Least(3, strength, NOBODY), amount);

        [Test]
        public void ItIsDrawnUpToFifteenHundredthsMore()
        {
            Spell spell = SpellOf(3, 900);
            float[] drawn = Enumerable.Range(0, DRAWS)
                .Select(_ => Spells.EffectsOn(spell, NOBODY, false, LARGE)[0].Amount / LARGE / 4000f).ToArray();
            Assert.That(drawn.Min(), Is.InRange(1f, 1.001f));
            Assert.That(drawn.Max(), Is.InRange(1.149f, 1.1501f));
            Assert.That(drawn.Average(), Is.EqualTo(1.075f).Within(0.004f));
            Assert.That(drawn.Count(one => one < 1.0375f) / (float)DRAWS, Is.EqualTo(0.25f).Within(0.05f));
        }

        [Test]
        public void TheFactorAndWhatTheTargetSaysOfMagicChangeIt()
        {
            Spell spell = SpellOf(3, 900);
            Assert.That(Least(spell, NOBODY, 2f), Is.InRange(8000f, 8000f * NEAR));
            Assert.That(Least(spell, Data.Add("Snail", ("hurt_mystech", ".25")), 1f), Is.InRange(1000f, 1000f * NEAR));
            Assert.That(Least(spell, Data.Add("Snail", ("hurt_mystech", "2")), 0.5f), Is.InRange(4000f, 4000f * NEAR));
        }

        [Test]
        public void ATargetThatMagicDoesNotHurtGetsTheEffectAllTheSame() =>
            Assert.That(
                Text(Spells.EffectsOn(SpellOf(4, 900), Data.Add("Snail", ("hurt_mystech", "0")), false, 1f)),
                Is.EqualTo("slow=0"));

        [TestCase("red", 3, 0.25f)]
        [TestCase("yellow", 0, 0.5f)]
        [TestCase("GREEN", 0, 1.5f)]
        [TestCase("cyan", 0, 1.75f)]
        [TestCase("blue", 0, 0.75f)]
        [TestCase("purple", 7, 0.25f)]
        [TestCase("magenta", 5, 1.5f)]
        [TestCase("white", 7, 0.5f)]
        [TestCase("mauve", 7, 1f)]
        public void TheTargetsColourAndTheKindChangeIt(string colour, int kind, float factor) =>
            Begins(Least(kind, 900, Data.Add("Snail", ("color", colour))), 4000f * factor);

        [TestCase(0, "burn", "extinguish")]
        [TestCase(1, "nuts", "unnuts")]
        [TestCase(2, "poison", "cure_poison")]
        [TestCase(3, "freeze", "unfreeze")]
        [TestCase(4, "slow", "haste")]
        [TestCase(5, "winky", "unwinky")]
        [TestCase(6, "bane", "boon")]
        [TestCase(7, "psyslave", "psyfree")]
        public void AmongFriendsHarmBecomesItsCure(int kind, string harm, string cure)
        {
            Spell spell = SpellOf(kind, 900);
            GameRecord target = Data.Add("Snail", ("color", "red"), ("hurt_mystech", "0"));
            Assert.That(Text(Spells.EffectsOn(spell, target, false, 1f)), Is.EqualTo(harm + "=0"));
            Assert.That(Text(Spells.EffectsOn(spell, target, true, 1f)), Is.EqualTo(cure + "=0"));
            Assert.That(
                Spells.EffectsOn(spell, NOBODY, true, 1f)[0].Amount, Is.InRange(4000f, 4600f), "It is as strong.");
        }

        [Test]
        public void AmongFriendsTheAmountIsMadeInTheSameWay()
        {
            Spell spell = SpellOf(3, 900);
            GameRecord target = Data.Add("Snail", ("color", "red"), ("hurt_mystech", "3"));
            // 4000 × 2 × 3 × 0.25
            float[] amounts = Enumerable.Range(0, DRAWS)
                .Select(_ => Spells.EffectsOn(spell, target, true, 2f * LARGE)[0].Amount / LARGE / 6000f)
                .ToArray();
            Assert.That(amounts.Min(), Is.InRange(0.9999f, NEAR));
            Assert.That(amounts.Max(), Is.InRange(1.149f, 1.1501f));
        }

        [Test]
        public void TheAmountIsAWholeNumber()
        {
            Spell spell = SpellOf(0, 40);
            float[] amounts = Enumerable.Range(0, DRAWS)
                .Select(_ => Spells.EffectsOn(spell, NOBODY, false, 0.01f)[0].Amount).ToArray();
            // From 6.89 to 7.93.
            Assert.That(amounts.Distinct().OrderBy(one => one), Is.EqualTo(new[] { 7f, 8f }));
            Assert.That(amounts.Count(one => one == 7f) / (float)DRAWS, Is.EqualTo(0.59f).Within(0.05f));
        }

        [Test]
        public void AWildSpellKillsWhateverTheTargetIs()
        {
            WildOnEveryNode();
            Slot(0, 0, Bug.WILD, 98, 392);
            GameRecord target = Data.Add("Snail", ("color", "red"), ("hurt_mystech", "0.1"));
            Assert.That(Text(Spells.EffectsOn(Look(), target, false, 2f)), Is.EqualTo("bane=9999;sphere=2000;safe=1"));
            Assert.That(Text(Spells.EffectsOn(Look(), target, true, 2f)), Is.EqualTo("sphere=2000;safe=1"));
        }

        [Test]
        public void AWildBugThatFeedsASpellGivesItAnArea()
        {
            Slot(0, 0, 4, 1, 56, WHITE | RED);
            Slot(1, 0, 4, 1, 56);
            Node(1, Bug.WILD);
            GameRecord target = Data.Add("Snail", ("hurt_mystech", "0"));
            Assert.That(Text(Spells.EffectsOn(Look(), target, false, 1f)), Is.EqualTo("slow=0;sphere=2000;safe=1"));
            Assert.That(Text(Spells.EffectsOn(Look(), target, true, 1f)), Is.EqualTo("haste=0;sphere=2000;safe=1"));
            Assert.That(Text(Spells.EffectsOn(Look(1, 1), target, false, 1f)), Is.EqualTo("slow=0"));
        }

        private Spell SpellOf(int kind, int strength)
        {
            Anew();
            Slot(0, 0, kind, 1, strength);
            return Look();
        }

        private float Least(int kind, int strength, GameRecord target) => Least(SpellOf(kind, strength), target, 1f);

        private float Least(Spell spell, GameRecord target, float factor) => Enumerable.Range(0, DRAWS)
            .Min(_ => Spells.EffectsOn(spell, target, false, factor * LARGE)[0].Amount) / LARGE;

        private static void Begins(float least, float amount) =>
            Assert.That(least, Is.InRange(amount * 0.9999f, amount * NEAR));
    }
}
