using NUnit.Framework;
using Overdue.Battles;
using Overdue.Mystech;

namespace Overdue.Tests
{
    /// <summary>
    /// What is left in the next battle when one ends while the player is choosing. So it is too when the party changes.
    /// </summary>
    [TestFixture]
    public sealed class ChoiceCutOffTests
    {
        private ChoiceStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new ChoiceStage();
            stage.Oda.Member.Bouge = 60f;
        }

        [TestCase("TAB")]
        [TestCase("ESCAPE")]
        [TestCase("MOUSE2")]
        public void TheFirstStepBackGivesUpTheOldChoice(string key)
        {
            stage.Press("5");
            stage.EndAndBegin();
            Assert.That(stage.Asked + stage.News + stage.Viewed, Is.Empty);
            stage.Press(key);
            Assert.That(stage.Asked, Is.EqualTo("for nobody"));
            Assert.That(stage.Viewed, Is.EqualTo("let go"));
            Assert.That(stage.News, Is.EqualTo("SelectionAborted"));
            Assert.That(stage.Choice.Asked, Is.EqualTo(stage.Tam), "and it goes on to the next one");
            stage.Press(key);
            Assert.That(stage.Asked, Is.EqualTo("for nobody"), "only once");
        }

        [Test]
        public void ItIsGivenUpOnlyWhenSomebodyIsAsked()
        {
            stage.Press("2");
            stage.Oda.Gauge = stage.Tam.Gauge = 0f;
            stage.EndAndBegin();
            stage.Press("TAB");
            Assert.That(stage.Asked + stage.News, Is.Empty);
            stage.Tam.Gauge = 1f;
            stage.Frame();
            stage.Press("TAB");
            Assert.That(stage.News, Is.EqualTo("SelectionAborted"));
        }

        [Test]
        public void TheBattleNeverStandsStillForNobody()
        {
            stage.Press("1");
            stage.Oda.Gauge = stage.Tam.Gauge = 0f;
            stage.Begin();
            stage.Frame();
            Assert.That(stage.Asked, Is.EqualTo("for Oda, for nobody"));
            Assert.That(stage.News, Is.EqualTo("SelectionAborted"));
            Assert.That(stage.Viewed, Does.EndWith("let go"));
            Assert.That(stage.Battle.Choosing, Is.Null);
        }

        [Test]
        public void ATurnThatIsChosenEndsTheOldChoiceToo()
        {
            stage.Press("2");
            stage.EndAndBegin();
            stage.Press("1 1 ENTER TAB");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Attack Oda Gnaw"));
            Assert.That(stage.News, Is.Empty);
        }

        [Test]
        public void ButUseDoesNot()
        {
            stage = new ChoiceStage(spots: "1 event_use=lever");
            stage.Press("1");
            stage.EndAndBegin();
            stage.Press("6");
            Assert.That(stage.Asked, Does.StartWith("Use Oda"));
            stage.Press("TAB");
            Assert.That(stage.News, Is.EqualTo("SelectionAborted"));
        }

        [Test]
        public void DuringALookItIsGivenUpAndWhoIsAskedStays()
        {
            stage.Press("2");
            stage.EndAndBegin();
            stage.Battle.Turn = Turn.Skill(stage.Vex, stage.Gnaw, stage.Data.Add("Peek", "effect=see_hp:1"));
            stage.Frame();
            stage.Press("TAB");
            Assert.That(stage.Asked, Is.EqualTo("for nobody"));
            Assert.That(stage.News, Is.EqualTo("SelectionAborted"));
            Assert.That(stage.Choice.Asked, Is.EqualTo(stage.Oda));
        }

        [Test]
        public void AfterAStrikeNobodyCanStepUntilHeGoesBackFromTargets()
        {
            stage.Order(1);
            stage.EndAndBegin();
            stage.Press("TAB TAB 2");
            Assert.That(stage.Aim, Is.EqualTo("Open spot 6"), "the first aim does not ask for it");
            stage.Press("TAB");
            stage.Order(2);
            stage.Point(50, 370);
            Assert.That(stage.Aim, Is.EqualTo("Refused Vex"));
            Assert.That(stage.Choice.Help, Is.EqualTo("CantAttackWith, Oda, Vex, Stick"));
            stage.Press("8");
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            stage.Hold(50, 370);
            Assert.That(stage.Asked, Does.EndWith("for Oda"));
            stage.Release();
            stage.PointAway();
            stage.Press("TAB 1 TAB");
            stage.Order(2);
            stage.Point(50, 370);
            Assert.That(stage.Aim, Is.EqualTo("Open spot 6"));
        }

        [Test]
        public void AStepGoesToTheAimedSpotAlsoWhenOneOfThePartyIsJudged()
        {
            stage.Order(3);
            stage.ClickRow(1, 2);
            stage.EndAndBegin();
            stage.Press("2 1");
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToUseOn, Oda, Salve, Oda"));
            Assert.That(stage.Aim, Is.EqualTo("Open kindly spot 6"), "the faces are not up, so he is not aimed at");
            Assert.That(stage.Viewed, Is.EqualTo("from 1, at 6"));
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Move Oda 6"));
        }

        [Test]
        public void WhatWasTakenFirstJudgesWhateverTheCommandIs()
        {
            stage.Order(3);
            stage.ClickRow(1, 2);
            stage.EndAndBegin();
            stage.Order(1);
            stage.Point(18, 370);
            Assert.That(stage.Aim, Is.EqualTo("Refused kindly Gnaw"));
            Assert.That(stage.Choice.Help, Is.EqualTo("CantUseOn, Oda, Salve, Gnaw"));
            stage.Point(230, 400);
            Assert.That(stage.Aim, Is.EqualTo("Open kindly Vex"));
            stage.Hold(230, 400);
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Attack Oda Vex"));
        }

        [Test]
        public void SoASkillThatHeCannotPayIsChosen()
        {
            stage.Order(3);
            stage.ClickRow(2, 2);
            stage.EndAndBegin();
            stage.SetBouge(10f);
            stage.Press("5 3");
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"), "the first aim asks for the skill itself");
            stage.Press("1");
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToUseOn, Oda, Bomb, Gnaw"));
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Skill Oda Gnaw Storm"));
        }

        [Test]
        public void ASkillThatIsNotThereFailsInSilence()
        {
            stage.Order(3);
            stage.ClickRow(2, 2);
            stage.EndAndBegin();
            stage.Press("5 9 1");
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw"));
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, for nobody"));
            Assert.That(stage.Heard, Is.EqualTo("select, select"));
            Assert.That(stage.Choice.IsAiming, Is.True);
        }

        [Test]
        public void AThingComesBeforeASkillAndASkillBeforeAWeapon()
        {
            stage.Order(1);
            stage.EndAndBegin();
            stage.Order(5);
            stage.ClickRow(1, 3);
            stage.Point(18, 370);
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToDoOn, Oda, Jab, Gnaw"));
            stage.EndAndBegin();
            stage.PointAway();
            stage.Order(3);
            stage.ClickRow(1, 2);
            stage.Point(230, 400);
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToUseOn, Oda, Salve, Vex"));
            stage.Hold(230, 400);
            stage.Release();
            stage.PointAway();
            stage.Tam.Gauge = 0f;
            stage.Oda.Gauge = 1f;
            stage.Frame();
            stage.Order(1);
            stage.Point(230, 400);
            Assert.That(stage.Choice.Help, Is.EqualTo("CantDoOn, Oda, Jab, Vex"), "the Salve went with its turn");
        }

        [Test]
        public void ADeviceJudgesWhenNothingElseIsLeft()
        {
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(1, 5) };
            stage.Begin();
            stage.Press("4 1");
            stage.EndAndBegin();
            stage.Order(2);
            stage.Point(50, 370);
            Assert.That(stage.Aim, Is.EqualTo("Open kindly Vex"));
            Assert.That(stage.Choice.Help, Is.EqualTo("UseMystechDeviceOnFriend, Oda, the Charm, Vex"));
            Assert.That(stage.Viewed, Does.EndWith("at 2"));
            stage.EndAndBegin();
            stage.Order(1);
            stage.EndAndBegin();
            stage.Order(2);
            stage.Point(50, 370);
            Assert.That(stage.Choice.Help, Is.EqualTo("CantAttackWith, Oda, Vex, Stick"), "a weapon comes before it");
        }

        [Test]
        public void AWholeSideStaysMarkedUntilTheNextAim()
        {
            stage.SetBouge(60f);
            stage.Order(5);
            stage.ClickRow(3, 3);
            stage.Point(51, 370);
            stage.PointAway();
            stage.Battle.Phase = Phase.Closing;
            stage.Frame();
            Assert.That(stage.Aim + stage.Choice.IsWholeSide, Is.EqualTo("NowhereFalse"));
            stage.EndAndBegin();
            Assert.That(stage.Aim, Is.EqualTo("Nowhere Gnaw Nib"));
            Assert.That(stage.Mark, Is.EqualTo("no icon, no face, all"));
            stage.Press("1");
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw Nib"), "the first aim leaves it");
            Assert.That(stage.Mark, Is.EqualTo("icon 0, no face, all"));
            stage.Press("ENTER");
            Assert.That(stage.Asked, Does.EndWith("Attack Oda Gnaw"));
            Assert.That(stage.Mark, Is.EqualTo("no icon, no face, all"), "and so does the strike");
            stage.Press("1 TAB");
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Mark, Is.EqualTo("no icon, no face"));
        }

        [Test]
        public void PointingAtAPlaceEndsAWholeSideAndTheFirstAimDoesNot()
        {
            stage.SetBouge(60f);
            stage.Press("5 3");
            stage.Point(51, 370);
            stage.PointAway();
            stage.EndAndBegin();
            stage.SetBouge(15f);
            stage.Press("5 3");
            stage.EndAndBegin();
            Assert.That(stage.Choice.IsWholeSide, Is.True, "a skill that he cannot pay is none");
            stage.Press("2");
            Assert.That(stage.Choice.IsWholeSide, Is.True);
            stage.Point(18, 370);
            Assert.That(stage.Choice.IsWholeSide, Is.False);
            Assert.That(stage.Aim, Is.EqualTo("Open spot 7"));
        }

        [Test]
        public void ARowThatWasChosenStaysSoAndForOneWithoutItItIsHisFirst()
        {
            stage.Data.SpellRows.Add(new SpellRow(0, "Spark", true));
            stage.Data.SpellRows.Add(new SpellRow(1, "Mist", true));
            stage.Data.SpellPowers[1] = new[] { ChoiceData.Power(4, 20) };
            stage.Data.BanglePowers = new[] { ChoiceData.Power(1, 3) };
            stage.Tam.Member.Worn.Add(new Stories.Thing("Bangle"));
            stage.Begin();
            stage.Order(4);
            stage.ClickRow(2, 2);
            stage.EndAndBegin();
            stage.Oda.Gauge = 0f;
            stage.Frame();
            stage.Press("4 1 1 ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Tam, Mystech Tam Gnaw row 0 times 1"));
        }
    }
}
