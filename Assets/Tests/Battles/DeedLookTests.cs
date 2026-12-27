using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>The skill that lays somebody open for a while.</summary>
    public sealed class DeedLookTests
    {
        [Test]
        public void HeIsLookedAtForTwentySeconds()
        {
            DeedStage stage = Look(out Fighter rho);
            Assert.That(stage.Diary, Is.EqualTo(new[] { "put on Gnaw color_stun=1", "play skills/look" }));
            Assert.That(stage.Scenes.Last.Order.Source, Is.SameAs(rho.Body));
            Assert.That(stage.Scenes.Last.Order.IsAmbient, Is.False);
            Assert.That(stage.Battle.Busy, Is.Empty);

            stage.Tick(60);
            stage.Scenes.Last.End();
            stage.Tick(59);
            Assert.That(stage.Battle.News, Is.Empty);
            stage.Gnaw.Member.Health = 20.9f;
            stage.Tick();
            Assert.That(stage.Battle.News, Is.EqualTo(new[] { "<Scanned Gnaw's record 20 40>" }));

            stage.Tick(79);
            Assert.That(stage.Ended, Is.EqualTo(0));
            stage.Tick();
            Assert.That(stage.Ended, Is.EqualTo(1));
            Assert.That(stage.Battle.News, Has.Count.EqualTo(1));
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(20.9f));
            stage.Tick(300);
            Assert.That(stage.Ended, Is.EqualTo(1));
            Assert.That(stage.Battle.News, Has.Count.EqualTo(1));
        }

        [Test]
        public void WhatIsOnHimIsTold()
        {
            DeedStage stage = Look(out _);
            foreach (string effect in new[] { "poison", "haste", "color_stun", "nuts", "see_hp" })
            {
                stage.Gnaw.Effects.Add(new EffectOn(effect, 1f, false));
            }

            stage.Tick(120);
            Assert.That(
                stage.Battle.News,
                Is.EqualTo(new[] { "<ScannedWithEffects Gnaw's record 40 40 Poison <ColorStunned> Nuts >" }));
        }

        [Test]
        public void ASecondLookIsAsLongAsTheFirst()
        {
            DeedStage stage = Look(out Fighter rho);
            stage.Tick(200);
            stage.Battle.News.Clear();
            stage.Skill(rho, "A Look", stage.Gnaw);
            stage.Tick(119);
            Assert.That(stage.Battle.News, Is.Empty);
            stage.Tick(80);
            Assert.That(stage.Battle.News, Has.Count.EqualTo(1));
            Assert.That(stage.Ended, Is.EqualTo(1));
            stage.Tick();
            Assert.That(stage.Ended, Is.EqualTo(2));
        }

        [Test]
        public void ItIsOverWithTheBattle()
        {
            DeedStage stage = Look(out _);
            stage.Deeds.Stop();
            stage.Tick(300);

            Assert.That(stage.Ended, Is.EqualTo(0));
            Assert.That(stage.Battle.News, Is.Empty);
        }

        [Test]
        public void WhomHeLooksAtCanHaveAScriptForIt()
        {
            var stage = new DeedStage();
            Fighter gnaw = stage.With(stage.Gnaw, "a_look_override", "stares");
            Begin(stage, gnaw);

            Assert.That(stage.Scenes.Last.Name, Is.EqualTo("battle/monster_rat/stares"));
        }

        private static DeedStage Look(out Fighter rho)
        {
            var stage = new DeedStage();
            rho = Begin(stage, stage.Gnaw);
            return stage;
        }

        private static Fighter Begin(DeedStage stage, Fighter at)
        {
            var record = stage.Data.Add("rho");
            var rho = new Fighter(new Overdue.Stories.Member("Rho"), record, Side.Party, 78, null)
            {
                Spot = stage.Spot(4), Body = stage.Level.Add(DeedData.Words("classname", "character_rho")),
            };
            stage.Battle.Fighters.Add(rho);
            stage.Data.Add("A Look", "attack_type", "setup", "effect", "color_stun=1", "script", "skills/look");
            stage.Skill(rho, "A Look", at);
            return rho;
        }
    }
}
