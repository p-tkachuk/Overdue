using System.Linq;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>Commands for the course of the battle: section 3 of the spec, and what counts for all of them.</summary>
    public sealed class BattleCourseTests
    {
        [Test]
        public void EachCommandIsThereOnce()
        {
            var stage = new BattleCommandStage(isFought: false);
            Assert.That(stage.Dialogs.Names, Is.EquivalentTo(new[]
            {
                "battle_endintro", "battle_endturn", "battle_endbattle", "battle_stoptime", "battle_starttime",
                "battle_setnumbosses", "updatebattlebars", "battle_choice_disable", "battle_choice_enable",
                "battle_affectnodeoccupant", "battle_unaffectnodeoccupant", "battle_swapoccupants",
                "battle_swapplayers", "battle_removefrombattle", "battle_resettimer", "battle_spawnmonster",
                "battle_focusonnode", "battle_attachnode", "battle_detachnode", "battle_positionnode",
                "battle_getturnentuid", "battle_getturncharname", "battle_getattachednodeuid",
                "battle_gethandlefromuid", "battle_getuidfromkey", "battle_gethitpoints", "battle_isnodeoccupied",
            }));
            Assert.That(stage.Console.Names, Is.EquivalentTo(new[]
            {
                "battlestart", "battlewin", "showbattlegrid", "cylcam_yawbounds", "bedvoladj",
            }));
        }

        [TestCase("battle_endintro", "end opening")]
        [TestCase("battle_endturn", "end turn")]
        [TestCase("battle_endbattle", "end Ended")]
        public void TheCourseIsAsked(string line, string asked)
        {
            var stage = new BattleCommandStage();
            stage.Say(line);
            Assert.That(stage.Asked, Is.EqualTo(new[] { asked }));
        }

        [Test]
        public void TimeIsStoppedAsOftenAsItIsAskedButNeverLessThanNotAtAll()
        {
            var stage = new BattleCommandStage();
            stage.Say("battle_starttime");
            Assert.That(stage.Battle.Stops, Is.EqualTo(0));
            stage.Say("battle_stoptime");
            stage.Say("battle_stoptime");
            Assert.That(stage.Battle.Stops, Is.EqualTo(2));
            stage.Say("battle_starttime");
            Assert.That(stage.Battle.Stops, Is.EqualTo(1));
        }

        [Test]
        public void ThePlayerCannotChooseWhatIsBarred()
        {
            var stage = new BattleCommandStage();
            foreach (string word in new[] { "beat", "Move", "item", "mystech", "skill", "ACTION" })
            {
                stage.Dialogs.Variables["@choice$"] = word;
                stage.Say("battle_choice_disable @choice$");
            }

            Assert.That(stage.Battle.Barred, Is.EquivalentTo(new[]
            {
                Deed.Attack, Deed.Move, Deed.Item, Deed.Mystech, Deed.Skill, Deed.Use,
            }));
            stage.Say("battle_choice_enable beat");
            stage.Say("battle_choice_enable action");
            Assert.That(
                stage.Battle.Barred, Is.EquivalentTo(new[] { Deed.Move, Deed.Item, Deed.Mystech, Deed.Skill }));
            Assert.That(stage.Logged, Is.Empty);
        }

        [Test]
        public void AWordThatThereIsNotBarsNothing()
        {
            var stage = new BattleCommandStage();
            stage.Say("battle_choice_disable attack");
            Assert.That(stage.Battle.Barred, Is.Empty);
            Assert.That(stage.Logged, Has.Count.EqualTo(1));
        }

        [Test]
        public void BossesAreCountedByADialog()
        {
            var stage = new BattleCommandStage();
            stage.Dialogs.Variables["LEFT"] = "3";
            stage.Say("battle_setnumbosses LEFT");
            Assert.That(stage.Battle.Bosses, Is.EqualTo(3));
        }

        [Test]
        public void TheBarsTellHowEverybodyIsNow()
        {
            var stage = new BattleCommandStage();
            stage.Hero.Member.Nrg = 12f;
            stage.Say("updatebattlebars");
            Assert.That((stage.Hero.ToldHealth, stage.Hero.ToldNrg), Is.EqualTo((BattleCommandStage.HERO_HEALTH, 12f)));
        }

        /// <summary>What is asked for before the first battle and after one, and with whom, does not matter.</summary>
        [Test]
        public void NothingHappensWithoutABattle()
        {
            var stage = new BattleCommandStage(isFought: false);
            SayAll(stage);
            stage.Commands.Take(stage.Battle, stage.Course);
            stage.Commands.Take(null, null);
            SayAll(stage);
            Assert.That(stage.Asked, Is.Empty);
            Assert.That(stage.Logged, Is.Empty);
            Assert.That(stage.Battle.Stops + stage.Battle.Rising.Count + stage.Battle.Barred.Count, Is.EqualTo(0));
        }

        /// <summary>
        /// An entry of a dialog that runs meanwhile can end the battle, and everything has to come to its end then.
        /// </summary>
        [TestCase("battle_spawnmonster Guard 13 script @who", "3=-1")]
        [TestCase("battle_swapoccupants 11 12", "")]
        [TestCase("battle_endbattle", "")]
        public void ABattleCanEndInTheMidstOfACommand(string line, string answer)
        {
            var stage = new BattleCommandStage();
            stage.Course.Meanwhile = () => stage.Commands.Take(null, null);
            Assert.That(stage.Say(line), Is.EqualTo(answer));
            Assert.That(stage.Asked, Has.Count.EqualTo(1), "nothing more is asked of what is over");
            Assert.That(stage.Say("battle_getturnentuid @who"), Is.EqualTo("0=-1"));
        }

        private static void SayAll(BattleCommandStage stage)
        {
            string[] answering = { "battle_getuidfromkey", "battle_gethitpoints", "battle_isnodeoccupied" };
            foreach (string name in stage.Dialogs.Names.Where(name => !answering.Contains(name)))
            {
                stage.Say(name + " 11 12 13 14");
            }

            stage.Say("battle_choice_disable beat");
            stage.Type("battlewin");
        }
    }
}
