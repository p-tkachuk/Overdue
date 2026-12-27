using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;

namespace Overdue.Tests
{
    /// <summary>The eight statuses: what keeps them off, and what some of them do more.</summary>
    [TestFixture]
    public class StatusTests
    {
        private static readonly string[] OF_THE_BODY = { "slow", "poison", "freeze", "burn" };
        private static readonly string[] OF_THE_MIND = { "bane", "winky", "nuts", "psyslave" };
        private static readonly string[] ALL = OF_THE_BODY.Concat(OF_THE_MIND).ToArray();

        // A gauge fills by this much in a second with the Speed of 60 that everybody has.
        private const float IN_SECOND = 1.6f / 8f;

        [Test]
        public void EachIsKeptOffByWhatIsMeantForIt()
        {
            string[] guards = ALL.Select(one => "prot_" + one)
                .Concat(new[] { "prot_physical", "prot_mind", "myssphere", "prot_statuseffects", "invulnerable" })
                .ToArray();
            foreach (string status in ALL)
            {
                string kind = OF_THE_BODY.Contains(status) ? "prot_physical" : "prot_mind";
                string[] meant = { kind, "prot_" + status, "myssphere", "prot_statuseffects" };
                foreach (string guard in guards)
                {
                    var fight = new Fight();
                    fight.Put(fight.Hero, guard, lasts: guard != "myssphere");

                    Assert.That(fight.Put(fight.Hero, status + "=2"), Is.EqualTo(status + "=2"), "It counts anyway");
                    bool isOn = Fight.On(fight.Hero).Split(' ').Contains(status);
                    Assert.That(isOn, Is.EqualTo(!meant.Contains(guard)), status + " " + guard);
                }
            }
        }

        [Test]
        public void WhatIsKeptOffDoesNothingAtAll()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "prot_mind=1", lasts: true);
            fight.Put(fight.Hero, "bane=1;winky=1");

            Assert.That(fight.Hero.Gauge, Is.EqualTo(0.5f));
            Assert.That(Fight.On(fight.Hero), Is.EqualTo("prot_mind"));

            Fighter foe = fight.Add(Side.Enemy);
            fight.Put(foe, "winky=1");
            Assert.That(Fight.On(foe), Is.EqualTo("winky " + SpoiltBy(fight.Twin)), "No dice were thrown before");
        }

        [Test]
        public void AProtectionCountsFromItsPlaceInTheRow()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "slow=1;prot_slow=1;slow=5", lasts: true);

            Assert.That(Fight.On(fight.Hero), Is.EqualTo("slow prot_slow"));
            Assert.That(fight.Hero.Effects[0].Amount, Is.EqualTo(1f));
        }

        [Test]
        public void BaneSetsTheGaugeBack()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "bane=1");
            Assert.That(fight.Hero.Gauge, Is.EqualTo(0.5f - 0.3f * IN_SECOND).Within(1e-5f));

            Fighter slow = fight.Add(Side.Enemy);
            fight.Put(slow, "slow=1;bane=1");
            Assert.That(slow.Gauge, Is.EqualTo(0.5f - 0.3f * IN_SECOND / 2).Within(1e-5f));

            Fighter late = fight.Add(Side.Enemy);
            late.Gauge = 0.01f;
            fight.Put(late, "bane=1");
            Assert.That(late.Gauge, Is.Zero);
        }

        [Test]
        public void WinkyEmptiesTheGaugeOnce()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "winky=1");
            Assert.That(fight.Hero.Gauge, Is.Zero);

            fight.Hero.Gauge = 0.7f;
            fight.Put(fight.Hero, "winky=1");
            Assert.That(fight.Hero.Gauge, Is.EqualTo(0.7f));
        }

        // Might is 21, Speed 60; the made-up figures follow from them.
        [TestCase(0, "remove_beat", 10f)]
        [TestCase(1, "remove_block", 16f)]
        [TestCase(2, "remove_mysbeat", 22f)]
        [TestCase(3, "remove_mysblock", 28f)]
        [TestCase(4, "remove_beefiness", 34f)]
        [TestCase(5, "remove_beatspeed", 30f)]
        public void WinkySpoilsOneFigureByHalf(int thrown, string effect, float amount)
        {
            int seed = Enumerable.Range(0, 1000).First(one => new Dice(one).Below(6) == thrown);
            var fight = new Fight(seed);

            Assert.That(fight.Put(fight.Hero, "winky=0.5", lasts: true), Is.EqualTo("winky=0.5"));

            Assert.That(Fight.On(fight.Hero), Is.EqualTo("winky " + effect));
            Assert.That(fight.Hero.Effects[1].Amount, Is.EqualTo(amount));
            Assert.That(fight.Hero.Effects[1].Lasts, "As the winky does");
        }

        [Test]
        public void EachNewWinkySpoilsWhatIsLeftAndItStaysSpoilt()
        {
            var fight = new Fight();
            fight.Hero.Member.BodyBonus = 6;
            fight.Hero.Member.MindBonus = 8;
            var left = new Dictionary<string, int>
            {
                ["remove_beat"] = 21, ["remove_block"] = 33, ["remove_mysbeat"] = 53, ["remove_mysblock"] = 65,
                ["remove_beefiness"] = 75, ["remove_beatspeed"] = 66,
            };
            for (int at = 0; at < 12; at++)
            {
                fight.Put(fight.Hero, "winky=1");
                string spoilt = SpoiltBy(fight.Twin);
                EffectOn last = fight.Hero.Effects[fight.Hero.Effects.Count - 1];

                Assert.That(last.Name, Is.EqualTo(spoilt));
                Assert.That(last.Lasts, Is.False);
                Assert.That(last.Amount, Is.EqualTo((float)(left[spoilt] / 2)));
                left[spoilt] -= left[spoilt] / 2;
            }

            fight.Put(fight.Hero, "unwinky=1");
            Assert.That(fight.Hero.Effects.Count, Is.EqualTo(12));
            fight.Advance(30f);
            Assert.That(fight.Hero.Effects.Count, Is.EqualTo(12));
        }

        [Test]
        public void OfThePartyWhoLosesHisWillTwiceHasItBack()
        {
            foreach (string first in new[] { "freeze", "nuts", "psyslave" })
            {
                foreach (string second in new[] { "freeze", "nuts", "psyslave" })
                {
                    var fight = new Fight();
                    fight.Put(fight.Hero, "poison=1;" + first + "=1", lasts: true);
                    fight.Put(fight.Hero, "prot_physical=1;prot_mind=1");
                    fight.Hero.Gauge = first == second ? 1f : 0.2f;

                    Assert.That(fight.Put(fight.Hero, second + "=1"), Is.EqualTo(second + "=1"));
                    Assert.That(Fight.On(fight.Hero), Is.EqualTo("poison prot_physical prot_mind"));
                    Assert.That(fight.Hero.Gauge, Is.EqualTo(0.95f));
                }
            }
        }

        [TestCase(Side.Enemy)]
        [TestCase(Side.Friend)]
        public void OthersLoseItAsOftenAsTheyLike(Side side)
        {
            var fight = new Fight();
            Fighter one = fight.Add(side);
            fight.Put(one, "freeze=1;nuts=1;psyslave=1;nuts=2");

            Assert.That(Fight.On(one), Is.EqualTo("freeze psyslave nuts"));
        }

        [Test]
        public void ThreeInARowLeaveTheThird()
        {
            var fight = new Fight();
            fight.Put(fight.Hero, "freeze=1;nuts=1;psyslave=1", lasts: true);

            Assert.That(Fight.On(fight.Hero), Is.EqualTo("psyslave"));
        }

        private static string SpoiltBy(Dice twin) => new[]
        {
            "remove_beat", "remove_block", "remove_mysbeat", "remove_mysblock", "remove_beefiness", "remove_beatspeed",
        }[twin.Below(6)];
    }
}
