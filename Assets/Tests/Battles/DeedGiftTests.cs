using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>The skills that do something for oneself or for the party, or move NRG about.</summary>
    public sealed class DeedGiftTests
    {
        [Test]
        public void OneIsForHimself()
        {
            DeedStage stage = Knowing("Veil", "effect", "stealth=1");
            stage.Skill("Veil", stage.Vex);

            Assert.That(stage.Diary, Is.EqualTo(new[] { "put on Vex stealth=1", "play skills/it" }));
            Assert.That(stage.Vex.Member.Bouge, Is.EqualTo(5f));
            Assert.That(stage.Battle.Busy, Is.Empty);
            Assert.That(stage.Scenes.Last.Order.IsAmbient, Is.False);
            stage.Scenes.Last.End();
            Assert.That(stage.Rising, Is.Empty);
            Assert.That(stage.Battle.News, Is.Empty);
            Assert.That(stage.Noted("tell"), Is.Empty);
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [Test]
        public void OneIsForTheWholeParty()
        {
            DeedStage stage = Knowing("Light", "effect", "resurrect=1;add_hp=9;party=1");
            Fighter pim = stage.Add("Pim", Side.Party, "character_pim", 4);
            Fighter friend = stage.Add("Nurse", Side.Friend, "npc_nurse", 5);
            pim.Member.Health = 0f;
            pim.HasFallen = true;
            pim.Gauge = 0.5f;
            pim.SecondsDead = 3f;
            stage.Skill("Light", pim);

            Assert.That(friend.Member.Health, Is.EqualTo(40f));
            Assert.That(stage.Diary, Is.EqualTo(new[]
            {
                "put on Vex resurrect=1 add_hp=9 party=1", "put on Pim resurrect=1 add_hp=9 party=1", "play skills/it",
            }));
            Assert.That(pim.IsDead, Is.False);
            Assert.That(pim.HasFallen, Is.True, "only an item takes that back");
            Assert.That(pim.Gauge, Is.EqualTo(0.5f));
            Assert.That(pim.SecondsDead, Is.EqualTo(3f));
            Assert.That(stage.Scenes.Last.Order.Source, Is.SameAs(stage.Vex.Body));
            Assert.That(stage.Scenes.Last.Order.Target, Is.SameAs(stage.Vex.Body));
        }

        [TestCase(30.5f, 100f, 20f, 0f, 50.5f, "NrgGiven(Pim:30)")]
        [TestCase(30f, 50f, 45f, 25f, 50f, "NrgGiven(Pim:5)")]
        [TestCase(0.5f, 100f, 20f, 0f, 20.5f, "NrgTaken(Pim:0)")]
        public void HeGivesWhatHeHasAndTheOtherCanTake(
            float own, float most, float others, float left, float then, string rising)
        {
            DeedStage stage = Giving(own, others, most, out Fighter pim);
            stage.Skill("<transfernrg>", pim);

            Assert.That(stage.Vex.Member.Nrg, Is.EqualTo(left));
            Assert.That(pim.Member.Nrg, Is.EqualTo(then));
            Assert.That(stage.Noted("put"), Is.Empty);
            Assert.That(stage.Rising, Is.Empty);
            Assert.That(stage.Scenes.Last.Order.Target, Is.SameAs(pim.Body));
            stage.Scenes.Last.End();
            Assert.That(stage.Rising, Is.EqualTo(rising));
            Assert.That(pim.ToldNrg, Is.EqualTo(then));
        }

        [TestCase(0f, 20f)]
        [TestCase(30f, 50f)]
        public void WhenHeCannotHeHasNotLostHisTurn(float own, float others)
        {
            DeedStage stage = Giving(own, others, 50f, out Fighter pim);
            stage.Skill("<transfernrg>", pim);

            Assert.That(stage.Diary, Is.EqualTo(new[] { "ready Vex" }));
            Assert.That(stage.Rising, Is.EqualTo("Nothing(Pim:<TransferCancelled>)"));
            Assert.That(stage.Vex.Member.Bouge, Is.EqualTo(5f));
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [Test]
        public void WhatOneLosesTheOtherGets()
        {
            DeedStage stage = Knowing("Drain", "effect", "nrg=99.5;color_stun=1", "self_effect", "add_nrg=99");
            stage.Skill("Drain", stage.Gnaw);

            Assert.That(stage.Diary, Is.EqualTo(new[]
            {
                "put on Gnaw nrg=99.5 color_stun=1", "put on Vex add_nrg=99", "play skills/it",
            }));
            Assert.That(stage.Scenes.Last.Order.Target, Is.SameAs(stage.Gnaw.Body));
            stage.Scenes.Last.End();
            Assert.That(stage.Rising, Is.EqualTo("NrgTaken(Gnaw:-99)"));
        }

        private static DeedStage Giving(float own, float others, float most, out Fighter pim)
        {
            DeedStage stage = Knowing("<transfernrg>", "effect", "add_nrg=9999", "self_effect", "nrg=9999");
            pim = stage.Add("Pim", Side.Party, "character_pim", 4);
            stage.Vex.Member.Nrg = own;
            pim.Member.Nrg = others;
            pim.Member.MostNrg = most;
            return stage;
        }

        private static DeedStage Knowing(string skill, params string[] pairs)
        {
            var stage = new DeedStage();
            var words = new[] { "attack_type", "unique", "bouge_cost", "15", "script", "skills/it" };
            stage.Data.Add(skill, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(words, pairs)));
            stage.Vex.Member.Bouge = 20f;
            return stage;
        }
    }
}
