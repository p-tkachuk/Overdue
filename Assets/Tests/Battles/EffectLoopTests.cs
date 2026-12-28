using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Parties;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>What is seen all the time of the effects that are on somebody.</summary>
    public sealed class EffectLoopTests
    {
        [TestCase("poison burn", ExpectedResult = "burn")]
        [TestCase("psyslave poison", ExpectedResult = "poison")]
        [TestCase("nuts psyslave", ExpectedResult = "psyslave")]
        [TestCase("freeze nuts", ExpectedResult = "nuts")]
        [TestCase("winky freeze", ExpectedResult = "freeze")]
        [TestCase("slow winky", ExpectedResult = "winky")]
        [TestCase("firefury slow", ExpectedResult = "slow")]
        [TestCase("stealth firefury", ExpectedResult = "stealth")]
        [TestCase("firefury stealth", ExpectedResult = "firefury")]
        [TestCase("slow", ExpectedResult = "")]
        [TestCase("nuts bane", ExpectedResult = "")]
        [TestCase("bane poison", ExpectedResult = "poison")]
        [TestCase("color_stun haste", ExpectedResult = "")]
        public string HighestIsSeen(string effects)
        {
            var stage = new CastStage();
            foreach (string effect in effects.Split(' '))
            {
                CastStage.Put(stage.Gnaw, effect);
            }

            stage.Spells.Reveal(stage.Gnaw);
            return stage.Seen(stage.Gnaw);
        }

        [TestCase("0", "mystech/amb_burn")]
        [TestCase("1", "battle/monster_queen/amb_burn")]
        public void LoopGoesRoundOnHim(string mark, string script)
        {
            var stage = new CastStage();
            Fighter queen = stage.Add("Queen", Side.Enemy, "monster_queen", 5, "mystech_2nd_override", mark);
            queen.Member.Health = 0f;
            CastStage.Put(queen, "burn");
            stage.Spells.Reveal(queen);
            SceneOrder order = stage.Scenes.Played.Single().Order;
            Assert.That(order.Script, Is.EqualTo(script));
            Assert.That((order.IsAmbient, order.GlidesBack, order.Loops), Is.EqualTo((true, false, true)));
            Assert.That((order.Source, order.Target), Is.EqualTo((queen.Body, queen.Body)));
        }

        [Test]
        public void NothingIsSeenUntilHeIsRevealed()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Gnaw, "poison");
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.Empty);
            stage.Spells.Reveal(stage.Gnaw);
            CastStage.Put(stage.Gnaw, "burn");
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.EqualTo("poison"));
            stage.Spells.Reveal(stage.Gnaw);
            Assert.That(stage.Seen(stage.Gnaw), Is.EqualTo("burn"));
            stage.Spells.Reveal(stage.Gnaw);
            Assert.That(stage.Names("amb"), Is.EqualTo("amb_poison amb_burn"));
        }

        [Test]
        public void WhatHasNoScriptHidesTheOneBefore()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Gnaw, "nuts");
            stage.Spells.Reveal(stage.Gnaw);
            CastStage.Put(stage.Gnaw, "bane");
            stage.Spells.Reveal(stage.Gnaw);
            Assert.That(stage.Seen(stage.Gnaw), Is.Empty);
        }

        [Test]
        public void HideEndsItButNotForOneWithoutEffects()
        {
            var stage = new CastStage();
            EffectOn poison = CastStage.Put(stage.Gnaw, "poison");
            stage.Spells.Reveal(stage.Gnaw);
            stage.Gnaw.Effects.Clear();
            stage.Spells.Hide(stage.Gnaw);
            Assert.That(stage.Seen(stage.Gnaw), Is.EqualTo("poison"));
            stage.Gnaw.Effects.Add(poison);
            stage.Spells.Hide(stage.Gnaw);
            Assert.That(stage.Seen(stage.Gnaw), Is.Empty);
        }

        // Others have cured him: it stays until he is hidden.
        [Test]
        public void WhatWasTakenFromHimIsStillSeen()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Gnaw, "add_beat", 0f);
            EffectOn burn = CastStage.Put(stage.Gnaw, "burn");
            stage.Spells.Reveal(stage.Gnaw);
            stage.Gnaw.Effects.Remove(burn);
            stage.Spells.Tick();
            stage.Spells.Reveal(stage.Gnaw);
            stage.Gnaw.Effects.Clear();
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.EqualTo("burn"));
        }

        [TestCase("burn")]
        [TestCase("slow")]
        [TestCase("color_stun")]
        [TestCase("fatimascreen")]
        [TestCase("myssphere")]
        public void AnyEffectThatRunsOutEndsIt(string effect)
        {
            var stage = new CastStage();
            CastStage.Put(stage.Gnaw, "poison");
            EffectOn other = CastStage.Put(stage.Gnaw, effect);
            stage.Spells.Reveal(stage.Gnaw);
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.Not.Empty);
            other.Left = 0.001f;
            stage.Gnaw.Effects.Remove(other);
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.Empty);
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.Empty);
        }

        // Also one that came while the loop was playing.
        [Test]
        public void EffectThatCameLaterEndsItToo()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Gnaw, "poison");
            stage.Spells.Reveal(stage.Gnaw);
            EffectOn slow = CastStage.Put(stage.Gnaw, "slow");
            stage.Spells.Tick();
            slow.Left = 0f;
            stage.Gnaw.Effects.Remove(slow);
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.Empty);
        }

        [Test]
        public void WhatLastsDoesNotRunOut()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Gnaw, "poison");
            EffectOn slow = CastStage.Put(stage.Gnaw, "slow", 0f, lasts: true);
            stage.Spells.Reveal(stage.Gnaw);
            stage.Gnaw.Effects.Remove(slow);
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.EqualTo("poison"));
        }

        // The dead lose what passes, however long it would have stayed.
        [Test]
        public void ItEndsWithWhatTheDeadLose()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Gnaw, "poison");
            CastStage.Put(stage.Gnaw, "add_beat", 0f, lasts: true);
            stage.Spells.Reveal(stage.Gnaw);
            stage.Gnaw.Member.Health = 0f;
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.EqualTo("poison"));
            stage.Gnaw.Effects.RemoveAt(0);
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.Empty);
        }

        [Test]
        public void WhoIsBusyIsHidden()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Gnaw, "poison");
            stage.Spells.Reveal(stage.Gnaw);
            stage.Battle.Busy.Add(stage.Gnaw);
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.Empty);
            stage.Spells.Tick();
            stage.Battle.Busy.Clear();
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.EqualTo("poison"));

            // Somebody has hidden him since, as his next turn has begun or an item was used on him.
            stage.Battle.Busy.Add(stage.Gnaw);
            stage.Spells.Tick();
            stage.Battle.Busy.Clear();
            stage.Spells.Hide(stage.Gnaw);
            stage.Spells.Tick();
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.Empty);
        }

        // The player begins to choose for one on whom an effect is still being shown.
        [Test]
        public void HideBeforeCountsNoMore()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Vex, "poison");
            stage.Battle.Busy.Add(stage.Vex);
            stage.Spells.Tick();
            stage.Spells.Hide(stage.Vex);
            stage.Spells.Tick();
            stage.Battle.Busy.Clear();
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Vex), Is.EqualTo("poison"));
        }

        // The aimed one of the blow is free again in the same tick.
        [Test]
        public void WhomABlowHasReachedBesideIsHidden()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Gnaw, "burn");
            CastStage.Put(stage.Nib, "burn");
            stage.Spells.Reveal(stage.Nib);
            stage.Battle.Busy.Add(stage.Gnaw);
            stage.Spells.Tick();
            stage.Battle.Busy.Clear();
            stage.Battle.ReachedBeside.Add(stage.Nib);
            stage.Spells.Tick();
            Assert.That((stage.Seen(stage.Gnaw), stage.Seen(stage.Nib)), Is.EqualTo(("burn", string.Empty)));
            Assert.That(stage.Battle.ReachedBeside, Is.Empty);
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Nib), Is.Empty);
        }

        // Somebody else has stopped its main script.
        [Test]
        public void SpellThatWasStoppedFreesItsTwoInTheSameTick()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Gnaw, "burn");
            stage.Cast(stage.Gnaw);
            stage.Spells.Tick();
            stage.Scenes.StopAll();
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw), Is.EqualTo("burn"));
        }

        // Only the caster and the one at whom it is aimed are seen again when it is over.
        [Test]
        public void SpellHidesAllWhomItReaches()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Nib, "invulnerable");
            foreach (Fighter one in new[] { stage.Vex, stage.Ora, stage.Gnaw, stage.Nib })
            {
                CastStage.Put(one, "burn");
                stage.Spells.Reveal(one);
            }

            stage.Reach(stage.Ora, stage.Nib);
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Seen(stage.Ora) + stage.Seen(stage.Nib), Is.Empty);
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Vex) + stage.Seen(stage.Gnaw), Is.Empty);
            stage.EndMain();
            stage.EndRest();
            stage.Spells.Tick();
            Assert.That(
                (stage.Seen(stage.Vex), stage.Seen(stage.Gnaw), stage.Seen(stage.Ora), stage.Seen(stage.Nib)),
                Is.EqualTo(("burn", "burn", string.Empty, string.Empty)));
        }

        [Test]
        public void WhomASpellHasCuredOfAllIsNotHidden()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Vex, "burn");
            stage.Spells.Reveal(stage.Vex);
            stage.Magic.Given["Vex's record"] = new[] { new Effect("cleanse", 1f) };
            stage.Reach(stage.Vex);
            stage.Cast(stage.Ora);
            Assert.That(stage.Vex.Effects, Is.Empty);
            Assert.That(stage.Seen(stage.Vex), Is.EqualTo("burn"));
        }

        [Test]
        public void StopEndsAllForGood()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Gnaw, "poison");
            CastStage.Put(stage.Vex, "nuts");
            stage.Spells.Reveal(stage.Gnaw);
            stage.Spells.Stop();
            Assert.That(stage.Seen(stage.Gnaw), Is.Empty);
            stage.Spells.Reveal(stage.Vex);
            stage.Battle.Busy.Add(stage.Gnaw);
            stage.Spells.Tick();
            stage.Battle.Busy.Clear();
            stage.Spells.Tick();
            Assert.That(stage.Seen(stage.Gnaw) + stage.Seen(stage.Vex), Is.Empty);
        }
    }
}
