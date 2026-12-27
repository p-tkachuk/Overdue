using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Section 5: what a chest or a monster drops. The records are Salve, Bangle, Cell and Purse.</summary>
    public class DropTests
    {
        private const int DRAWS = 4000;

        private readonly SkillRecords records = new SkillRecords();
        private readonly SkillGoods goods = new SkillGoods();
        private IDrops drops;

        [SetUp]
        public void SetUp()
        {
            foreach (string name in new[] { "Salve", "Bangle", "Cell", "HealGrease Complete", "HealGrease Plus",
                "TimeMinder Tear" })
            {
                records.Add(name);
            }

            drops = SkillsUnderTest.CreateDrops(records, goods, new Dice(7));
        }

        [TestCase("Cell", "Cell")]
        [TestCase("cell;SALVE=2;Cell", "2 Cell, 2 Salve")]
        [TestCase("Salve;Money=20;Nothing Known;money=5;100%Cell", "25 money, Salve, Cell")]
        [TestCase("Bangle;[Salve;Cell];Cell", "Bangle, Salve, Cell")]
        [TestCase("[Salve;Cell]Bangle", "Salve, Bangle")]
        [TestCase("Salve=3~3", "3 Salve")]
        public void WhatIsCertainIsAlwaysThere(string text, string expected)
        {
            Assert.That(Distinct(text), Is.EqualTo(new[] { expected }));
        }

        [Test]
        public void ARecordThatSaysNothingDropsNothing()
        {
            Assert.That((Shown(drops.Draw(null, 1)), Shown(drops.Draw(records.Find("Cell"), 1))), Is.EqualTo(("", "")));
        }

        [Test]
        public void EachPartHasAChanceOfItsOwn()
        {
            string[] drawn = Many("25%Salve;60%money=5~5;Cell").ToArray();

            AssertShare(drawn, one => one.Contains("Salve"), 0.25);
            AssertShare(drawn, one => one.Contains("money"), 0.6);
            AssertShare(drawn, one => one.Contains("Salve") && one.Contains("money"), 0.15);
            Assert.That(drawn, Has.All.Contain("Cell"));
        }

        [Test]
        public void AnAmountIsBetweenTwoNumbersAndNotTheSecond()
        {
            string[] drawn = Many("money=10~14").ToArray();

            for (int money = 10; money < 14; money++)
            {
                AssertShare(drawn, one => one == money + " money", 0.25);
            }
        }

        [Test]
        public void OfThoseInBracketsTheFirstThatIsThereCounts()
        {
            string[] drawn = Many("[40%Salve;50%Bangle;10%Cell]").ToArray();

            AssertShare(drawn, one => one == "Salve", 0.4);
            AssertShare(drawn, one => one == "Bangle", 0.3);
            AssertShare(drawn, one => one == "Cell", 0.3);
        }

        [TestCase(0, 1.0)]
        [TestCase(1, 1.0)]
        [TestCase(2, 0.5)]
        [TestCase(3, 0.1)]
        public void WhenItIsHarderLessIsLeftOfTheFirstBigSalve(int difficulty, double share)
        {
            string[] drawn = Many("healgrease COMPLETE;HealGrease Complete=5", difficulty).ToArray();

            AssertShare(drawn, one => one == "6 HealGrease Complete", share);
            AssertShare(drawn, one => one == "HealGrease Plus, 5 HealGrease Complete", 1.0 - share);
        }

        [TestCase(2, 1.0)]
        [TestCase(3, 0.5)]
        public void AtItsHardestTheFirstTearGoesTooIfItComesToThat(int difficulty, double share)
        {
            string[] drawn = Many("TimeMinder Tear;TimeMinder Tear=4", difficulty).ToArray();

            AssertShare(drawn, one => one == "5 TimeMinder Tear", share);
            AssertShare(drawn, one => one == "HealGrease Plus, 4 TimeMinder Tear", 1.0 - share);
        }

        [Test]
        public void ThePartyGetsAllAndOutOfAPurseItsMoney()
        {
            records.Add("Purse", "money=50;Cell");
            var party = new Party { Money = 7 };

            drops.Give(party, new Drop(100, new[]
            {
                new DroppedThings("Salve", 2), new DroppedThings("Purse", 2), new DroppedThings("Cell"),
            }));

            Assert.That((party.Money, string.Join(", ", goods.Given)), Is.EqualTo((207, "2 Salve, 1 Cell")));
        }

        private IEnumerable<string> Many(string text, int difficulty = 1)
        {
            GameRecord record = records.Add("Drawn", text);
            return Enumerable.Range(0, DRAWS).Select(_ => Shown(drops.Draw(record, difficulty)));
        }

        private string[] Distinct(string text) => Many(text).Distinct().ToArray();

        private static string Shown(Drop drop) => string.Join(", ", (drop.Money == 0 ? new string[0]
            : new[] { drop.Money + " money" }).Concat(
                drop.Things.Select(one => one.Count == 1 ? one.Name : one.Count + " " + one.Name)));

        // Chance alone strays so far once in many thousand times.
        private static void AssertShare(string[] drawn, Func<string, bool> isCounted, double share)
        {
            double tolerance = 4.5 * Math.Sqrt(share * (1.0 - share) / DRAWS);
            Assert.That(drawn.Count(isCounted) / (double)DRAWS, Is.EqualTo(share).Within(tolerance));
        }
    }
}
