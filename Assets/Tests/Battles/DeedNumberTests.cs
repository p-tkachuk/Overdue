using System.Linq;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>The numbers and the words by which a player learns what a deed has done, and when.</summary>
    public sealed class DeedNumberTests
    {
        [Test]
        public void NumbersRiseWhenTheScriptSaysSo()
        {
            var stage = new DeedStage();
            stage.Strike(stage.Gnaw);
            Assert.That(stage.Rising, Is.Empty);
            Assert.That(stage.Battle.ToRise, Has.Count.EqualTo(1));
            Assert.That(stage.Gnaw.ToldHealth, Is.Not.EqualTo(35f));

            stage.Scenes.Fight.ShowDamage();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
            Assert.That(stage.Battle.ToRise, Is.Empty);
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(35f));

            stage.Scenes.Last.End();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
        }

        [Test]
        public void WithoutTheMomentTheyRiseAtTheEnd()
        {
            var stage = new DeedStage();
            stage.Strike(stage.Gnaw);
            stage.Scenes.Last.End();

            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(35f));
        }

        [Test]
        public void ASecondMomentLetsThemRiseAgain()
        {
            var stage = new DeedStage();
            stage.Strike(stage.Gnaw);
            stage.Scenes.Fight.ShowDamage();
            stage.Battle.Rising[0].Age = 1f;
            stage.Scenes.Fight.ShowDamage();

            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5 Gnaw:5"));
            Assert.That(stage.Battle.Rising.Select(one => one.Age), Is.EqualTo(new[] { 1f, 0f }));
        }

        [Test]
        public void OnlyItsOwnNumbersRiseAgain()
        {
            var stage = new DeedStage();
            stage.Strike(stage.Gnaw);
            stage.Battle.ToRise.Add(new Rising(stage.Nib, "3", RisingKind.Help));
            stage.Scenes.Fight.ShowDamage();
            stage.Scenes.Fight.ShowDamage();

            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5 (Nib:3) Gnaw:5"));
        }

        [Test]
        public void AfterTheDeedNothingRisesAgain()
        {
            var stage = new DeedStage();
            stage.Strike(stage.Gnaw);
            stage.Scenes.Last.End();
            stage.Battle.Rising.Clear();
            stage.Battle.ToRise.Add(new Rising(stage.Nib, "3", RisingKind.Help));
            stage.Scenes.Fight.ShowDamage();
            stage.Scenes.Fight.ShowDamage();

            Assert.That(stage.Rising, Is.EqualTo("(Nib:3)"));
        }

        [TestCase(false, 0, "Gnaw:<Miss>")]
        [TestCase(true, 0, "")]
        [TestCase(true, 12, "Gnaw:12")]
        public void ANumberSaysHowABlowWent(bool hasLanded, int damage, string rising)
        {
            var stage = new DeedStage();
            stage.Blows.Results.Enqueue(new BlowResult(hasLanded, damage));
            stage.Strike(stage.Gnaw);
            stage.Scenes.Last.End();

            Assert.That(stage.Rising, Is.EqualTo(rising));
        }

        [Test]
        public void OneOfThePartyCanLetTheRestBeSeen()
        {
            var stage = new DeedStage();
            Fighter pim = stage.Add("Pim", Side.Party, "character_pim", 4);
            pim.Effects.Add(new EffectOn("see_hp", 1f, true));
            stage.Gnaw.Member.Health = 21.5f;
            stage.Strike(stage.Gnaw);
            stage.Scenes.Last.End();
            stage.Do(stage.Gnaw, MoveKind.Beat, 1);
            stage.Scenes.Last.End();

            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5/17<LeftOfHealth> Vex:5"));
        }

        [Test]
        public void WhatOnlyAnEnemyHasOnHimLetsNothingBeSeen()
        {
            var stage = new DeedStage();
            stage.Gnaw.Effects.Add(new EffectOn("see_hp", 1f, true));
            stage.Strike(stage.Gnaw);
            stage.Scenes.Last.End();

            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
        }

        [TestCase(false, 0, "<Missed>", 0)]
        [TestCase(true, 0, "<Missed>", 0)]
        [TestCase(true, 7, "<TakesDamage Gnaw's record 7>", 1)]
        public void TheLineOfHelpAndTheSpotAreToldAtTheEnd(bool hasLanded, int damage, string news, int told)
        {
            var stage = new DeedStage();
            stage.Blows.Results.Enqueue(new BlowResult(hasLanded, damage));
            stage.Strike(stage.Gnaw);
            Assert.That(stage.Battle.News, Is.Empty);

            stage.Gnaw.Spot = stage.Spot(4);
            stage.Scenes.Last.End();
            Assert.That(stage.Battle.News, Is.EqualTo(new[] { news }));
            Assert.That(stage.Noted("tell"), Is.EqualTo(Enumerable.Repeat("tell 4 event_shot", told)));
        }
    }
}
