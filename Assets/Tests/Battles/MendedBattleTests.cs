using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>What is otherwise in a battle when the player has its faults mended.</summary>
    public sealed class MendedBattleTests
    {
        private const string PICTURE = "icon_effect_", ENDING = ".tga";

        [TestCase(false, "psyslave winky")]
        [TestCase(true, "psyslave nuts winky")]
        public void WhoIsBesideHimselfHasThePictureOfIt(bool isMended, string expected)
        {
            PlaqueStage stage = Plaques(isMended);

            Assert.That(Effects(stage, "winky", "nuts", "psyslave"), Is.EqualTo(expected));
        }

        [TestCase(false, "deadish")]
        [TestCase(true, "bane haste prot_bane")]
        public void SoHaveTheOthersThatWereForgotten(bool isMended, string expected)
        {
            PlaqueStage stage = Plaques(isMended);

            Assert.That(Effects(stage, "deadish", "haste", "prot_bane", "bane"), Is.EqualTo(expected));
        }

        [Test]
        public void ABarIsNotLongerThanItsPlaque()
        {
            PlaqueStage stage = Plaques(isMended: true);
            Have(stage, 100f);
            string full = stage.Bar(PlaqueStage.HEALTH);
            Have(stage, 250f);

            Assert.That(stage.Bar(PlaqueStage.HEALTH), Is.EqualTo(full));
            Assert.That(stage.Paint("prochars2").Split(';')[0], Does.EndWith(" 250"), "The number tells of it.");
            Assert.That(stage.Oda.Member.Health, Is.EqualTo(250f));

            stage.Choices.MendsBattles = false;
            Assert.That(stage.Bar(PlaqueStage.HEALTH), Is.Not.EqualTo(full));
        }

        [Test]
        public void WhatComesBeyondTheMostIsNotLined()
        {
            PlaqueStage stage = Plaques(isMended: true);
            Have(stage, 100f);
            string full = stage.Bar(PlaqueStage.HEALTH);
            stage.Oda.ToldHealth = 180f;

            Assert.That(stage.Bar(PlaqueStage.HEALTH), Is.EqualTo(full));
        }

        [TestCase(false, "battle/monster_rat/monster_rat2_atak2_none")]
        [TestCase(true, "battle/monster_rat/monster_rat_atak2_none")]
        public void ABlowIsFoundByTheClassWhenNoFileHasItsName(bool isMended, string expected)
        {
            DeedStage stage = Deeds(isMended, "monster_rat/monster_rat_atak2_none");

            Assert.That(Blow(stage, "monster_rat2_atak2_none"), Is.EqualTo(expected));
        }

        [TestCase(
            "monster_rat2_atak2_none", "monster_rat/monster_rat2_atak2_none", "monster_rat/monster_rat_atak2_none")]
        [TestCase("monster_rat2_atak2_none", "monster_rat/monster_rat_atak3_none")]
        [TestCase("claw", "monster_rat/monster_rat_atak2_none")]
        public void AnyOtherBlowKeepsItsScript(string name, params string[] files) =>
            Assert.That(Blow(Deeds(true, files), name), Is.EqualTo("battle/monster_rat/" + name));

        [TestCase(false, 700)]
        [TestCase(true, Lighting.BY_MAP)]
        public void WhomAScriptBringsIsLitByTheMapOnceHeIsThere(bool isMended, int expected)
        {
            DeedStage stage = Deeds(isMended);
            Fighter brood = stage.Add("Brood", Side.Enemy, "monster_rat", 4);
            Entity made = brood.Body;
            Lamp lamp = made.Look.Lighting.Lamp;
            made.Look.Lighting = new Lighting(700, Vector3.One, lamp);
            brood.Body = null;
            stage.Deeds.Bring(brood, "battle/rat/comes", stage.End);
            stage.Scenes.Fight.Mark(made);
            Assert.That(made.Look.Lighting.Number, Is.EqualTo(700), "The script still plays.");
            stage.Scenes.Last.End();

            Assert.That(brood.Body, Is.SameAs(made));
            Assert.That(made.Look.Lighting.Number, Is.EqualTo(expected));
            Assert.That(made.Look.Lighting.Lamp, Is.EqualTo(lamp));
        }

        [Test]
        public void ASpellIsShownWithTheOneWhoCastsIt()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Scenes.Played[0].Order.StandIn, Is.Null);

            stage = new CastStage();
            stage.Choices.MendsBattles = true;
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Scenes.Played[0].Order.StandIn, Is.Not.Null);
        }

        [TestCase(false, "Refused Oda", "for Oda")]
        [TestCase(true, "Open spot 7", "for Oda, Move Oda 7")]
        public void AStrikeThatWasCutOffKeepsNobodyFromStepping(bool isMended, string aim, string asked)
        {
            ChoiceStage stage = Choosing(isMended);
            stage.Order(1);
            stage.EndAndBegin();
            stage.Order(2);
            stage.Point(18, 370);
            Assert.That(stage.Aim, Is.EqualTo(aim));

            stage.Hold(18, 370);
            Assert.That(stage.Asked, Is.EqualTo(asked));
        }

        [TestCase(false, "ClickToDoOn, Oda, Storm, Gnaw", "for Oda, Attack Oda Gnaw")]
        [TestCase(true, "IsOutOfRange, Oda, Gnaw", "for Oda")]
        public void ASkillForAWholeSideThatWasCutOffLetsHimStrikeAnybody(bool isMended, string help, string asked)
        {
            ChoiceStage stage = Choosing(isMended);
            stage.Ground.Far.Add("1-4");
            AimAtAll(stage);
            stage.EndAndBegin();
            for (int turn = 0; turn < 2; turn++)
            {
                stage.Course.Asked.Clear();
                stage.Order(1);
                stage.Point(18, 370);
                Assert.That(stage.Choice.Help, Is.EqualTo(help));

                stage.Hold(18, 370);
                Assert.That(stage.Asked, Is.EqualTo(asked), "also the second time");
                stage.Release();
                stage.PointAway();
                stage.Press("TAB");
                stage.Tam.Gauge = 0f;
                stage.Oda.Gauge = 1f;
                stage.Frame();
            }
        }

        [TestCase(false, "Nowhere Gnaw Nib")]
        [TestCase(true, "Nowhere")]
        public void NobodyIsMarkedAsTheNextBattleBegins(bool isMended, string expected)
        {
            ChoiceStage stage = Choosing(isMended);
            AimAtAll(stage);
            stage.PointAway();
            stage.EndAndBegin();

            Assert.That(stage.Aim, Is.EqualTo(expected));
        }

        [TestCase(false, "Refused Oda")]
        [TestCase(true, "Open spot 7")]
        public void SoItIsWhenThePartyChanges(bool isMended, string expected)
        {
            ChoiceStage stage = Choosing(isMended);
            stage.Order(1);
            stage.Swap(stage.Vex, "Pim");
            stage.Order(2);
            stage.Point(18, 370);

            Assert.That(stage.Aim, Is.EqualTo(expected));
        }

        [TestCase(false, "Nowhere Gnaw Nib")]
        [TestCase(true, "Nowhere")]
        public void TheMarksOfAThingForAllStayWhenItIsUsed(bool isMended, string expected)
        {
            ChoiceStage stage = Choosing(isMended);
            AimThingAtAll(stage);
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw Nib"));

            stage.Hold(18, 370);
            stage.Release();
            stage.PointAway();
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Item Oda Gnaw Quake"));
            Assert.That(stage.Aim, Is.EqualTo(expected));

            stage.EndAndBegin();
            Assert.That(stage.Aim, Is.EqualTo(expected), "nor in the next battle");
        }

        [TestCase(false, "Nowhere Gnaw Nib")]
        [TestCase(true, "Nowhere")]
        public void SoTheyDoWhenItIsGoneAndItCanStillBeTriedAgain(bool isMended, string expected)
        {
            ChoiceStage stage = Choosing(isMended);
            AimThingAtAll(stage);
            FailWithThing(stage);
            Assert.That(stage.Asked, Is.EqualTo("for Oda, for nobody"));
            Assert.That(stage.Aim, Is.EqualTo(expected));
            Assert.That(stage.Choice.IsAiming, Is.True);

            stage.Things.Add(new Stories.Thing("Quake"));
            stage.Point(51, 370);
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw Nib"));

            stage.Hold(51, 370);
            Assert.That(stage.Asked, Does.EndWith("Item Oda Nib Quake"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AfterAThingThatWasGoneHeStepsAsEver(bool isNextBattle)
        {
            ChoiceStage stage = Choosing(isMended: true);
            AimThingAtAll(stage);
            FailWithThing(stage);
            GoOn(stage, isNextBattle);
            stage.Order(2);
            stage.Point(18, 370);
            Assert.That(stage.Aim, Is.EqualTo("Open spot 7"));

            stage.Hold(18, 370);
            Assert.That(stage.Asked, Does.EndWith("Move Oda 7"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AndHeStrikesOnlyWhomHeCanReach(bool isNextBattle)
        {
            ChoiceStage stage = Choosing(isMended: true);
            stage.Ground.Far.Add("1-4");
            AimThingAtAll(stage);
            FailWithThing(stage);
            GoOn(stage, isNextBattle);
            stage.Order(1);
            stage.Point(18, 370);
            Assert.That(stage.Choice.Help, Is.EqualTo("IsOutOfRange, Oda, Gnaw"));

            stage.Hold(18, 370);
            Assert.That(stage.Asked, Does.EndWith("for Oda"), "and no strike");
        }

        [TestCase(false, "TAB", "Open kindly Gnaw")]
        [TestCase(true, "TAB", "Open Gnaw")]
        [TestCase(false, "ENTER", "Open kindly Gnaw")]
        [TestCase(true, "ENTER", "Open Gnaw")]
        public void AStrikeByItsNumberHasTheColorOfWhatWasBefore(bool isMended, string end, string expected)
        {
            ChoiceStage stage = Choosing(isMended);
            stage.Tam.Gauge = 0f;
            stage.Press("3 1 " + end);
            stage.Oda.Gauge = 1f;
            stage.Frame();
            stage.Press("1");

            Assert.That(stage.Aim, Is.EqualTo(expected));
        }

        // With Storm, which is for all enemies.
        private static void AimAtAll(ChoiceStage stage)
        {
            stage.SetBouge(60f);
            stage.Order(5);
            stage.ClickRow(3, 3);
            stage.Point(18, 370);
        }

        // With Quake, which is for all enemies too.
        private static void AimThingAtAll(ChoiceStage stage)
        {
            stage.Data.Add("Quake", "type=item effect=hurt:9;radial:2000 use_target=monster");
            stage.Things.Add(new Stories.Thing("Quake"));
            stage.Order(3);
            stage.ClickRow(3, 3);
            stage.Point(18, 370);
        }

        // The last thing is gone as he chooses it.
        private static void FailWithThing(ChoiceStage stage)
        {
            stage.Things.RemoveAt(stage.Things.Count - 1);
            stage.Click(18, 370);
            stage.PointAway();
        }

        private static void GoOn(ChoiceStage stage, bool isNextBattle)
        {
            if (isNextBattle)
            {
                stage.EndAndBegin();
            }
            else
            {
                stage.Press("TAB");
            }
        }

        private static ChoiceStage Choosing(bool isMended)
        {
            var stage = new ChoiceStage();
            stage.Choices.MendsLeftoverAim = isMended;
            return stage;
        }

        private static PlaqueStage Plaques(bool isMended)
        {
            var stage = new PlaqueStage();
            stage.Choices.MendsBattles = isMended;
            return stage;
        }

        private static DeedStage Deeds(bool isMended, params string[] files)
        {
            var stage = new DeedStage();
            stage.Choices.MendsBattles = isMended;
            foreach (string file in files)
            {
                stage.Files.All[$"scripts/battle/{file}.s"] = new byte[0];
            }

            return stage;
        }

        private static string Blow(DeedStage stage, string script)
        {
            stage.Data.Add("Sting", "beatscript", script);
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Sting");
            return stage.Scenes.Last.Name;
        }

        private static string Effects(PlaqueStage stage, params string[] names)
        {
            foreach (string name in names)
            {
                stage.Oda.Effects.Add(new EffectOn(name, 0f, false));
            }

            return string.Join(" ", stage.Paint(PICTURE).Split(';').Select(one =>
            {
                int start = one.IndexOf(PICTURE, System.StringComparison.Ordinal) + PICTURE.Length;
                return one.Substring(start, one.IndexOf(ENDING, System.StringComparison.Ordinal) - start);
            }));
        }

        // At once, as at the beginning of a battle.
        private static void Have(PlaqueStage stage, float health)
        {
            stage.Oda.Member.Health = health;
            stage.Begin();
            stage.Settle();
        }
    }
}
