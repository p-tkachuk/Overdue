using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>The numbers of a spell, when they rise, and what its scripts say.</summary>
    public sealed class CastNumberTests
    {
        [Test]
        public void NumbersRiseWhenTheScriptSaysSo()
        {
            var stage = new CastStage();
            stage.Reach(stage.Nib);
            stage.Cast(stage.Gnaw);
            Assert.That(stage.ToRise, Is.EqualTo("Gnaw:5 Nib:5"));
            Assert.That(stage.Rising, Is.Empty);

            stage.Scenes.Fight.ShowDamage();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5 Nib:5"));
            Assert.That(stage.ToRise, Is.Empty);
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(35f));

            stage.EndMain();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5 Nib:5"));
            Assert.That(stage.Noted("show"), Has.Length.EqualTo(1));
        }

        [Test]
        public void ElseTheyRiseWithTheEndOfTheMainScript()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            stage.EndMain();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(35f));
        }

        [Test]
        public void ScriptCanSaySoMoreThanOnce()
        {
            var stage = new CastStage();
            stage.Reach(stage.Nib);
            stage.Cast(stage.Gnaw);
            stage.Scenes.Fight.ShowDamage();
            stage.Battle.Rising[0].Age = 2f;
            stage.Battle.ToRise.Add(new Rising(stage.Vex, "of another", RisingKind.Help));
            stage.Scenes.Fight.ShowDamage();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5 Nib:5 (Vex:of another) Gnaw:5 Nib:5"));
            Assert.That(stage.Battle.Rising.Select(one => one.Age), Is.EqualTo(new[] { 2f, 0f, 0f, 0f, 0f }));
        }

        [Test]
        public void HealthThatIsLeftCanBeSeen()
        {
            var stage = new CastStage();
            Fighter tam = stage.Add("Tam", Side.Enemy, "Character_tam", 5);
            CastStage.Put(stage.Ora, "see_hp");
            stage.Gnaw.Member.Health = 40.5f;
            stage.Reach(tam);
            stage.Cast(stage.Gnaw);
            Assert.That(stage.ToRise, Is.EqualTo("Gnaw:5/36<LeftOfHealth> Tam:5"));
        }

        [Test]
        public void TheDeadLetTheOthersSeeItToo()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Ora, "see_hp", 0f, lasts: true);
            stage.Ora.Member.Health = 0f;
            stage.Cast(stage.Gnaw);
            Assert.That(stage.ToRise, Is.EqualTo("Gnaw:5/35<LeftOfHealth>"));
        }

        [Test]
        public void EnemiesDoNotSeeItForTheParty()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Nib, "see_hp");
            stage.Cast(stage.Gnaw);
            Assert.That(stage.ToRise, Is.EqualTo("Gnaw:5"));
        }

        [Test]
        public void HelpIsShownWithoutHarm()
        {
            var stage = new CastStage();
            stage.Magic.Given["Ora's record"] = new[]
            {
                new Effect("boon", 3f), new Effect("add_hp", 12.9f), new Effect("haste", 8f), new Effect("boon", 0f),
            };
            stage.Cast(stage.Ora);
            Assert.That(stage.ToRise, Is.EqualTo("(Ora:12)"));
        }

        // Also what a hostile spell gives, but only when it does no harm.
        [TestCase(0.4f, "(Gnaw:3)")]
        [TestCase(2f, "Gnaw:2")]
        public void HarmGoesBeforeHelp(float harm, string shown)
        {
            var stage = new CastStage();
            stage.Magic.Given["Gnaw's record"] = new[] { new Effect("boon", 3f), new Effect("poison", harm) };
            stage.Cast(stage.Gnaw);
            Assert.That(stage.ToRise, Is.EqualTo(shown));
        }

        [Test]
        public void NothingRisesForNothing()
        {
            var stage = new CastStage();
            stage.Magic.Given["Ora's record"] = new[] { new Effect("boon", 3f), new Effect("boon", 0.5f) };
            stage.Cast(stage.Ora);
            stage.EndMain();
            Assert.That(stage.Rising, Is.Empty);
            Assert.That(stage.Ora.ToldHealth, Is.EqualTo(43.5f));
        }

        [Test]
        public void WhileARingIsOnNothingIsShown()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            stage.Scenes.Fight.Spread(300f);
            stage.Scenes.Fight.ShowDamage();
            Assert.That(stage.Rising, Is.Empty);
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(40f));
            Assert.That(stage.Noted("spread", "show"), Is.Empty);

            // It is off by that.
            stage.Scenes.Fight.ShowDamage();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RingDoesNotKeepThemBackAtTheEnd(bool isPutOff)
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            stage.Scenes.Fight.Spread(300f);
            if (isPutOff)
            {
                stage.Scenes.Fight.ShowDamage();
            }

            stage.EndMain();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
        }

        [Test]
        public void WithoutASpellAllIsHandedOn()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            stage.EndMain();
            stage.EndRest();
            stage.Diary.Clear();
            stage.Battle.ToRise.Add(new Rising(stage.Nib, "of a blow", RisingKind.Harm));
            stage.Scenes.Fight.Spread(300f);
            stage.Scenes.Fight.ShowDamage();
            stage.Scenes.Fight.ShowDamage();
            Assert.That(stage.Diary, Is.EqualTo(new[] { "spread 300", "show damage", "show damage" }));
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5 Nib:of a blow"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WhatIsNotAboutSpellsIsAlwaysHandedOn(bool isInSpell)
        {
            var stage = new CastStage();
            if (isInSpell)
            {
                stage.Cast(stage.Gnaw);
            }

            stage.Diary.Clear();
            Entity stone = stage.Before.Found = stage.Level.Add(CastData.Words("classname", "stone"));
            ISceneFight fight = stage.Scenes.Fight;
            Assert.That((fight.Find(7, true), fight.Find(8, false)), Is.EqualTo((stone, stone)));
            Assert.That((fight.CanMove(stone), fight.CanMove(stage.Vex.Body)), Is.EqualTo((false, true)));
            Assert.That((fight.CanTurn(stone), fight.CanTurn(stage.Vex.Body)), Is.EqualTo((true, false)));
            fight.Mark(stone);
            Assert.That(
                stage.Diary, Is.EqualTo(new[] { "find 7 True", "find 8 False", $"mark {stone.Number}" }));
        }
    }
}
