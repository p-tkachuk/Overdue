using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The figures of a battle and the effects behind them: sections 4 and 5 of the spec.</summary>
    public sealed class BattleFigureTests : PartyTestBase
    {
        // might, agility, wisdom
        [TestCase(40, 20, 10, 30, 15, 10, 25, 40, 20)]
        [TestCase(41, 20, 11, 30, 15, 11, 26, 41, 20)]
        [TestCase(0, 0, 0, 0, 0, 0, 0, 0, 0)]
        public void TheyComeFromTheAttributes(
            int might, int agility, int wisdom, int beat, int block, int mysticBeat, int mysticBlock, int beefiness,
            int speed)
        {
            Same(
                With(might, agility, wisdom), string.Empty, beat, block, mysticBeat, mysticBlock, beefiness, speed);
        }

        [Test]
        public void TheBonusesAreAdded()
        {
            BattleFigures found = Members.Figures(With(40, 20, 10), 5, 3, Things.Effects("remove_beefiness=50"));

            // Before the percents: half of 45.
            Assert.That(Written(found), Is.EqualTo(new[] { 30, 15, 13, 28, 22, 25 }));
        }

        [TestCase("add_block=50", 30, 30, 20, 30, 40, 20)]
        [TestCase("add_mysblock=50", 30, 20, 20, 45, 40, 20)]
        [TestCase("add_beefiness=50", 30, 20, 20, 30, 60, 20)]
        [TestCase("add_beatspeed=50", 30, 20, 20, 30, 40, 30)]
        [TestCase("remove_beat=50", 15, 20, 20, 30, 40, 20)]
        [TestCase("remove_block=50", 30, 10, 20, 30, 40, 20)]
        [TestCase("remove_mysbeat=50", 30, 20, 10, 30, 40, 20)]
        [TestCase("remove_mysblock=50", 30, 20, 20, 15, 40, 20)]
        [TestCase("remove_beefiness=50", 30, 20, 20, 30, 20, 20)]
        [TestCase("remove_beatspeed=50", 30, 20, 20, 30, 40, 10)]
        [TestCase("prot_slow=1;hp=50", 30, 20, 20, 30, 40, 20)]
        public void EffectsChangeThem(
            string effects, int beat, int block, int mysticBeat, int mysticBlock, int beefiness, int speed)
        {
            Same(With(40, 20, 20), effects, beat, block, mysticBeat, mysticBlock, beefiness, speed);
        }

        [Test]
        public void PercentsOfOneFigureAreAddedUp()
        {
            Attributes attributes = With(40, 20, 21);

            // Block is 20.5, and 137% of it, and then 107%.
            Assert.That(Figures(attributes, "add_block=17;add_block=20").Block, Is.EqualTo(28));
            Assert.That(Figures(attributes, "add_block=17;remove_block=30;add_block=20").Block, Is.EqualTo(21));
        }

        [Test]
        public void BlockIsCutOnlyAtTheEnd()
        {
            // 175% of 10.5 is 18.4 for the block, and that of 10 is 17.5 for the others. 90% of 11 is 9.9.
            Assert.That(Figures(With(0, 11, 10), "add_block=75").Block, Is.EqualTo(18));
            Assert.That(Figures(With(11, 0, 10), "add_mysblock=75").MysticBlock, Is.EqualTo(17));
            Assert.That(Figures(With(12, 11, 0), "remove_beat=10").Beat, Is.EqualTo(9));
        }

        [Test]
        public void ATextOfEffectsIsRead()
        {
            Assert.That(
                Things.Effects("tohit=90;hp=105.5; Add_Block = 17 ;sleep;;-=1"),
                Is.EqualTo(new[]
                {
                    new Effect("tohit", 90f), new Effect("hp", 105.5f), new Effect("add_block", 17f),
                    new Effect("sleep", 0f), new Effect("-", 1f),
                }));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase(";;")]
        public void ATextCanHaveNoEffects(string text)
        {
            Assert.That(Things.Effects(text), Is.Empty);
        }

        [Test]
        public void AMembersEffectsAreThoseOfTheGear()
        {
            Member rho = Join("Rho");
            Wear(rho, "Block Ring");
            Wear(rho, "Copper Kettle"); // Its damage is no effect.
            Wear(rho, "Small Cell");
            Wear(rho, "Speed Ring");

            Assert.That(
                Things.EffectsOf(rho).Select(one => (one.Name, one.Amount)),
                Is.EqualTo(new[]
                {
                    ("add_block", 17f), ("add_max_nrg", 100f), ("add_max_shields", 20f), ("add_beatspeed", 34f),
                }));
        }

        private static Attributes With(int might, int agility, int wisdom) => new Attributes(might, agility, wisdom);

        private static int[] Written(BattleFigures of) =>
            new[] { of.Beat, of.Block, of.MysticBeat, of.MysticBlock, of.Beefiness, of.Speed };

        private BattleFigures Figures(Attributes attributes, string effects) =>
            Members.Figures(attributes, 0, 0, Things.Effects(effects));

        private void Same(Attributes attributes, string effects, params int[] expected) =>
            Assert.That(Written(Figures(attributes, effects)), Is.EqualTo(expected));
    }
}
