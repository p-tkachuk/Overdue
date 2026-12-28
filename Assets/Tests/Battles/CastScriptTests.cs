using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Mystech;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>By which scripts a spell is shown.</summary>
    public sealed class CastScriptTests
    {
        [Test]
        public void MainScriptHasTheView()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Names(), Is.EqualTo("m1fx_poison-03"));
            SceneOrder order = stage.Scenes.Played[0].Order;
            Assert.That(order.Script, Is.EqualTo("mystech/m1fx_poison-03"));
            Assert.That((order.IsAmbient, order.GlidesBack, order.Loops), Is.EqualTo((false, true, false)));
            Assert.That((order.Source, order.Target), Is.EqualTo((stage.Vex.Body, stage.Gnaw.Body)));
        }

        [Test]
        public void KindsOnNodesHaveSmallScriptsBeside()
        {
            var stage = new CastStage();
            stage.Magic.Spell = new Spell(0, 9, 20, 1, "Spite", new[] { 0, 1 });
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Names(), Is.EqualTo("m1fx_poison-01 m2fx_poison m2fx_burn"));
            SceneOrder order = stage.Scenes.Played[2].Order;
            Assert.That((order.IsAmbient, order.GlidesBack, order.Loops), Is.EqualTo((true, false, false)));
            Assert.That((order.Source, order.Target), Is.EqualTo((stage.Vex.Body, stage.Gnaw.Body)));

            // Nobody waits for them.
            stage.EndMain();
            foreach (CastScript one in stage.Scenes.Played.Where(one => one.Name.EndsWith("secondary")).ToArray())
            {
                one.End();
            }

            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [Test]
        public void ScriptThatIsNotThereGivesWay()
        {
            var stage = new CastStage();
            stage.Magic.Spell = new Spell(0, 9, 20, 6, "Spite", new[] { 2, 3 });
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Names(), Is.EqualTo("m1fx_poison-04 m2fx_hexc"));
        }

        [Test]
        public void LastOneGivesTheSign()
        {
            var stage = new CastStage();
            Fighter tam = stage.Add("Tam", Side.Friend, "character_tam", 5);
            stage.Reach(stage.Ora, stage.Vex, tam);
            stage.Cast(stage.Ora);
            stage.EndMain();
            Assert.That(stage.Scenes.Played.Select(one => one.Name), Is.EqualTo(new[]
            {
                "mystech/m1fx_poison-03", "mystech/m1fx_poison-01_secondary", "mystech/m1fx_poison-01_secondary",
                "mystech/m1fx_poison-01_secondary",
            }));
        }

        [Test]
        public void WhomItMissesDoesNotGiveTheSign()
        {
            var stage = new CastStage();
            Fighter tam = stage.Add("Tam", Side.Friend, "character_tam", 5);
            CastStage.Put(tam, "invulnerable");
            stage.Reach(tam);
            stage.Cast(stage.Ora);
            Assert.That(stage.Names(), Is.EqualTo("m1fx_poison+01"));
        }

        [Test]
        public void SpellGoesOnWithoutMainScript()
        {
            var stage = new CastStage();
            stage.Magic.Spell = new Spell(3, 9, 20, 3, "Spite", new[] { 1 });
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
            Assert.That(stage.Names("m2fx"), Is.EqualTo("m2fx_burn"));
            Assert.That(stage.Battle.News, Has.Count.EqualTo(1));
            Assert.That(stage.Ended, Is.EqualTo(1));
            Assert.That(stage.Busy, Is.Empty);
        }

        [Test]
        public void SecondScriptIsPlayedOnEach()
        {
            var stage = new CastStage();
            stage.Reach(stage.Nib);
            stage.Cast(stage.Gnaw);
            stage.EndMain();
            CastScript[] second = stage.Scenes.Played.Skip(1).ToArray();
            Assert.That(
                second.Select(one => one.Name),
                Is.EqualTo(new[] { "mystech/m1fx_poison-01_secondary", "mystech/m1fx_poison-01_secondary" }));
            Assert.That(
                second.Select(one => (one.Order.Source, one.Order.Target)),
                Is.EqualTo(new[] { (stage.Gnaw.Body, stage.Gnaw.Body), (stage.Nib.Body, stage.Nib.Body) }));
            Assert.That(second.All(one => one.Order.IsAmbient && !one.Order.GlidesBack && !one.Order.Loops), Is.True);
        }

        [TestCase("1", "battle/monster_queen/m1fx_poison-01_secondary")]
        [TestCase("0", "mystech/m1fx_poison-01_secondary")]
        public void OneCanHaveSecondScriptsOfHisOwn(string mark, string script)
        {
            var stage = new CastStage();
            Fighter queen = stage.Add("Queen", Side.Enemy, "monster_queen", 5, "mystech_2nd_override", mark);
            stage.Reach(stage.Gnaw);
            stage.Cast(queen);
            stage.EndMain();
            Assert.That(stage.Scenes.Played.Skip(1).Select(one => one.Name), Is.EqualTo(new[] { script, script }));
        }

        // It goes by the one at whom the spell is aimed.
        [Test]
        public void ThoseOfOthersDoNotCount()
        {
            var stage = new CastStage();
            Fighter queen = stage.Add("Queen", Side.Enemy, "monster_queen", 5, "mystech_2nd_override", "1");
            stage.Reach(queen);
            stage.Cast(stage.Gnaw);
            stage.EndMain();
            Assert.That(stage.Names(), Does.Not.Contain("battle/"));
        }
    }
}
