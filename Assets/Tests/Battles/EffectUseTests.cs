using System;
using System.Collections.Generic;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>Whether a thing or a skill is of use to somebody now.</summary>
    [TestFixture]
    public class EffectUseTests
    {
        [TestCase("item", true)]
        [TestCase("BattleSkill", true)]
        [TestCase("weapon", false)]
        [TestCase(null, false)]
        public void OnlyItemsAndSkillsAreUsed(string type, bool isOfUse)
        {
            Assert.That(IsOfUse(new Fight().Hero, Thing(type, ("effect", "add_hp=5"))), Is.EqualTo(isOfUse));
        }

        [TestCase("add_hp=5", 500f, 40f, true)]
        [TestCase("add_hp=5", 1000f, 40f, false)]
        [TestCase("add_hp=5", 0f, 40f, false)]
        [TestCase("add_nrg=5", 1000f, 40f, true)]
        [TestCase("add_nrg=5", 500f, 100f, false)]
        [TestCase("resurrect=1", 0f, 40f, true)]
        [TestCase("resurrect=1", 1f, 40f, false)]
        [TestCase("nrg=9999", 500f, 40f, false)]
        [TestCase("nevermiss=1", 1000f, 100f, true)]
        [TestCase("color_stun=1", 1000f, 100f, true)]
        [TestCase("nrg=5;add_hp=5;add_nrg=5", 1000f, 100f, false)]
        [TestCase("add_hp=5;add_nrg=5", 1000f, 40f, true)]
        public void ByHealthAndNrg(string effects, float health, float nrg, bool isOfUse)
        {
            Fighter hero = new Fight().Hero;
            hero.Member.Health = health;
            hero.Member.Nrg = nrg;

            Assert.That(IsOfUse(hero, Thing("item", ("effect", effects))), Is.EqualTo(isOfUse));
            Assert.That(hero.Member.Health, Is.EqualTo(health));
            Assert.That(hero.Effects, Is.Empty);
        }

        [TestCase("hp=5", "see_hp=1", true)]
        [TestCase("hp=5", "invulnerable=1", false)]
        [TestCase("slow=1", "prot_mind=1", true)]
        [TestCase("slow=1", "prot_physical=1", false)]
        [TestCase("slow=1", "prot_slow=1", false)]
        [TestCase("slow=1", "prot_burn=1", true)]
        [TestCase("bane=1", "prot_physical=1", true)]
        [TestCase("bane=1", "prot_mind=1", false)]
        [TestCase("bane=1", "prot_bane=1", false)]
        [TestCase("bane=1", "prot_mind=1;prot_bane=1;myssphere=1", true)]
        [TestCase("burn=1", "prot_burn=1;prot_statuseffects=1", true)]
        [TestCase("burn=1", "burn=1", true)]
        [TestCase("haste=1", "slow=1", true)]
        [TestCase("cure_poison=1", "poison=1", true)]
        [TestCase("extinguish=1", "burn=1", true)]
        [TestCase("unfreeze=1", "freeze=1", true)]
        [TestCase("unwinky=1", "winky=1", true)]
        [TestCase("unnuts=1", "nuts=1", true)]
        [TestCase("psyfree=1", "psyslave=1", true)]
        [TestCase("haste=1;cure_poison=1;extinguish=1;unfreeze=1;unwinky=1;unnuts=1;psyfree=1", "bane=1", false)]
        public void ByWhatIsOnHim(string effects, string on, bool isOfUse)
        {
            foreach (bool lasts in new[] { false, true })
            {
                var fight = new Fight();
                fight.Put(fight.Hero, on, lasts);

                Assert.That(IsOfUse(fight.Hero, Thing("item", ("effect", effects))), Is.EqualTo(isOfUse));
            }
        }

        [Test]
        public void WhatHasNoEffectIsForItsOwner()
        {
            Fighter cook = new Fight().Hero;

            Assert.That(IsOfUse(cook, Thing("item", ("use_sequence", "7:5"), ("owner", "cOOk"))), Is.True);
            Assert.That(IsOfUse(cook, Thing("item", ("use_sequence", "7:5"), ("owner", "Baker"))), Is.False);
            Assert.That(IsOfUse(cook, Thing("item", ("use_sequence", "7:5"))), Is.False);
            Assert.That(IsOfUse(cook, Thing("item", ("owner", "Cook"))), Is.False);
            GameRecord withEffect = Thing("item", ("use_sequence", "7:5"), ("owner", "Cook"), ("effect", "nrg=1"));
            Assert.That(IsOfUse(cook, withEffect), Is.False);
        }

        private static bool IsOfUse(Fighter on, GameRecord thing) => new Fight().Effects.IsOfUse(on, thing);

        private static GameRecord Thing(string type, params (string Key, string Value)[] more)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (type != null)
            {
                values.Add("type", type);
            }

            foreach ((string key, string value) in more)
            {
                values.Add(key, value);
            }

            return new GameRecord("Soup", RecordKind.Object, values);
        }
    }
}
