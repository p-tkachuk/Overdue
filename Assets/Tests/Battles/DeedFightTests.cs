using System;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What scripts ask of a battle, and the scripts of dying and of coming.</summary>
    public sealed class DeedFightTests
    {
        [Test]
        public void ANumberIsThatOfASpotOrOfSomebody()
        {
            var stage = new DeedStage();
            stage.Gnaw.Member.Health = 0f;

            Entity Find(int number, bool isWhoIsThere) => stage.Scenes.Fight.Find(number, isWhoIsThere);
            Assert.That(Find(2, false), Is.SameAs(stage.Spot(2).Entity));
            Assert.That(Find(2, true), Is.SameAs(stage.Gnaw.Body), "also a dead one");
            Assert.That(Find(5, true), Is.Null);
            Assert.That(Find(stage.Nib.Number, false), Is.SameAs(stage.Nib.Body));
            Assert.That(Find(stage.Nib.Number, true), Is.SameAs(stage.Spot(3).Entity));
            Assert.That(Find(77, false), Is.Null);
        }

        [Test]
        public void SomeAreKeptInTheirPlaceOrTheirDirection()
        {
            var stage = new DeedStage();
            Fighter stone = stage.Add("Stone", Side.Enemy, "monster_stone", 4, "nomove", "0");
            Fighter post = stage.Add("Post", Side.Enemy, "monster_post", 5, "norotate", string.Empty);
            Entity passer = stage.Level.Add(DeedData.Words("classname", "npc_passer"));

            Assert.That(stage.Scenes.Fight.CanMove(stone.Body), Is.False);
            Assert.That(stage.Scenes.Fight.CanTurn(stone.Body), Is.True);
            Assert.That(stage.Scenes.Fight.CanMove(post.Body), Is.True);
            Assert.That(stage.Scenes.Fight.CanTurn(post.Body), Is.False);
            Assert.That(stage.Scenes.Fight.CanMove(passer), Is.True);
            Assert.That(stage.Scenes.Fight.CanTurn(passer), Is.True);
        }

        [Test]
        public void AScriptMakesTheBodyOfWhoComes()
        {
            var stage = new DeedStage();
            Fighter brood = stage.Add("Brood", Side.Enemy, "monster_rat", 4);
            Entity made = brood.Body;
            Entity later = stage.Level.Add(DeedData.Words("classname", "monster_rat"));
            brood.Body = null;
            Entity whenEnded = null;
            stage.Deeds.Bring(brood, "battle/rat/comes", () => whenEnded = brood.Body);
            stage.Scenes.Fight.Mark(made);
            Assert.That(brood.Body, Is.Null, "The script still plays.");
            Assert.That(stage.Scenes.Last.Name, Is.EqualTo("battle/rat/comes"));
            Assert.That(stage.Scenes.Last.Order.IsAmbient, Is.False);
            Assert.That(stage.Scenes.Last.Order.GlidesBack, Is.True);
            Assert.That(stage.Scenes.Last.Order.Source, Is.Null);
            Assert.That(stage.Scenes.Last.Order.Target, Is.Null);

            stage.Scenes.Last.End();
            stage.Scenes.Fight.Mark(later);
            Assert.That(whenEnded, Is.SameAs(made), "He has it before anybody hears that he is there.");
            Assert.That(brood.Body, Is.SameAs(made));
        }

        [TestCase("", "", "", "battle/monster_rat/monster_rat_death")]
        [TestCase("rat/sinks", "", "", "rat/sinks")]
        [TestCase("", "0", "", "battle/monster_rat/monster_rat_death")]
        [TestCase("rat/sinks", "1", "1", "rat/sinks")]
        [TestCase("rat/sinks", "1", "", null)]
        [TestCase("rat/sinks", "1", "0", null)]
        public void ADeathIsShownBesideTheGame(string own, string boss, string isUsual, string script)
        {
            var stage = new DeedStage();
            Fighter gnaw = stage.With(stage.Gnaw, "deathscript", own, "boss", boss, "normaldeath", isUsual);
            stage.Deeds.Fall(gnaw, stage.End);
            if (script == null)
            {
                Assert.That(stage.Scenes.Played, Is.Empty);
                Assert.That(stage.Ended, Is.EqualTo(1));
                return;
            }

            Assert.That(stage.Ended, Is.EqualTo(0));
            Assert.That(stage.Scenes.Last.Name, Is.EqualTo(script));
            Assert.That(stage.Scenes.Last.Order.IsAmbient, Is.True);
            Assert.That(stage.Scenes.Last.Order.Source, Is.SameAs(gnaw.Body));
            Assert.That(stage.Scenes.Last.Order.Target, Is.SameAs(gnaw.Body));
            stage.Scenes.Last.End();
            Assert.That(stage.Ended, Is.EqualTo(1));
        }
    }
}
