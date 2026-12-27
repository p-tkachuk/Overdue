using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>What pointing does, what the line of help says, where the view looks, a look at somebody.</summary>
    [TestFixture]
    public sealed class ChoicePointingTests
    {
        private ChoiceStage stage;

        [SetUp]
        public void SetUp() => stage = new ChoiceStage();

        [Test]
        public void APointerThatRestsLeavesTheKeysAlone()
        {
            stage.Order(1);
            stage.Point(18, 370);
            stage.Point(20, 372);
            stage.Press("2");
            stage.Point(18, 370);
            Assert.That(stage.Aim, Is.EqualTo("Open Nib"));
            Assert.That(stage.Choice.Help, Is.EqualTo("AttackWith, Oda, Nib, Stick"));
            stage.PointAway();
            stage.Point(18, 370);
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw"));
            stage.Point(230, 400);
            Assert.That(stage.Aim, Is.EqualTo("Refused Vex"));
        }

        [Test]
        public void WhatComesUpUnderThePointerIsPointedAt()
        {
            stage.Click(18, 370);
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw"));
            stage.Press("TAB");
            Assert.That(stage.Choice.Help, Is.EqualTo("SelectBeatAttack"));
            stage.Hold(84, 370);
            Assert.That(stage.Choice.Help, Is.Empty, "in the frame of the click");
            stage.Release();
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToUseItem, Oda, Salve"));
        }

        [Test]
        public void AClickInTheFrameInWhichThePointerComesAimsFirst()
        {
            stage.Order(1);
            stage.Jump(51, 370);
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Attack Oda Nib"));
        }

        [Test]
        public void AClickOnARowToWhichThePointerHasJustComeSaysItsWordsFirst()
        {
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(2, 10), ChoiceData.Power(1, 5) };
            stage.Begin();
            stage.Press("4");
            stage.Jump(185, 384);
            Assert.That(stage.Choice.IsAiming, Is.True);
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToUseMystechDevice, Oda, the Charm"));
            stage.Release();
            stage.Press("TAB 4");
            Assert.That(stage.Cost, Is.EqualTo("0 5 10"));
        }

        [Test]
        public void AListThatKnowsARowSaysNothingInTheFrameOfTheClick()
        {
            stage.Order(5);
            stage.PointAtRow(1, 3);
            stage.Press("TAB");
            stage.Hold(150, 370);
            Assert.That(stage.Shown, Does.StartWith("BattleSkills"));
            Assert.That(stage.Choice.Help, Is.Empty);
        }

        [Test]
        public void LeavingItTakesOnlyTheHelpAway()
        {
            stage.Order(1);
            stage.Point(18, 370);
            stage.PointAway();
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw"));
            Assert.That(stage.Choice.Help, Is.Empty);
            stage.Press("7");
            Assert.That(stage.Choice.Help, Is.EqualTo("AttackWith, Oda, Gnaw, Stick"), "the last words");
            stage.Point(18, 370);
            stage.Frame(false);
            Assert.That(stage.Choice.Help, Is.Empty);
        }

        [Test]
        public void OldWordsComeBackWithAKeyAndStayWhenHeGoesBack()
        {
            stage.Point(18, 370);
            stage.PointAway();
            stage.Press("7");
            Assert.That(stage.Choice.Help, Is.Empty, "no command has this number");
            stage.Press("6");
            Assert.That(stage.Choice.Help, Is.EqualTo("SelectBeatAttack"), "it fails");
            stage.Press("5 1 TAB");
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToDoOnNumbered, Oda, Jab, Gnaw, 4"));
            stage.Begin();
            Assert.That(stage.Choice.Help, Is.Empty);
            stage.Press("1");
            Assert.That(stage.Choice.Help, Is.EqualTo("ClickToDoOnNumbered, Oda, Jab, Gnaw, 4"));
        }

        [Test]
        public void AClickThatFailsTakesTheHelpAway()
        {
            stage.Oda.Member.Bouge = 0f;
            stage.Hold(150, 370);
            Assert.That(stage.Heard, Is.EqualTo("error"));
            Assert.That(stage.Choice.Help, Is.Empty);
            stage.Release();
            Assert.That(stage.Choice.Help, Is.Empty);
            stage.Press("5");
            Assert.That(stage.Choice.Help, Is.EqualTo("SelectSkill"));
        }

        [Test]
        public void TheViewTurnsToWhomHePointsAt()
        {
            stage.Order(1);
            stage.Point(18, 370);
            stage.Point(51, 370);
            stage.Point(230, 400);
            stage.PointAway();
            stage.Press("TAB");
            Assert.That(stage.Viewed, Is.EqualTo("from 1, at 4, at 5, let go"));
            stage.Ground.Views.Clear();
            stage.Order(3);
            stage.Press("TAB TAB");
            Assert.That(stage.Viewed, Is.EqualTo("from 1, let go"));
        }

        [TestCase("3 1 2", "from 1, at 2")]
        [TestCase("3 1 9", "from 1, at 1")]
        [TestCase("3 1 2 9", "from 1, at 2")]
        [TestCase("4 1 1 9", "from 1, at 4")]
        [TestCase("1 2 9", "from 1, at 4, at 5")]
        public void ANumberTurnsTheViewAndOneBeyondThePartyToTheLast(string keys, string views)
        {
            stage.Ground.Useless.Add("Salve Tam");
            stage.Press(keys);
            Assert.That(stage.Viewed, Is.EqualTo(views));
        }

        [TestCase("Salve Tam", "3 1 3 9")]
        [TestCase("Mend Vex", "5 2 2 9")]
        public void AfterARefusalNobodyIsTheLast(string useless, string keys)
        {
            stage.Ground.Useless.Add(useless);
            stage.Press(keys);
            Assert.That(stage.Aim, Is.EqualTo("Nowhere kindly"));
            Assert.That(stage.Viewed, Is.EqualTo("from 1"));
        }

        [Test]
        public void WhomAnEarlierChoiceAimedAtIsForgotten()
        {
            stage.Press("3 1 2 TAB 3 3 9");
            Assert.That(stage.Viewed, Is.EqualTo("from 1, at 2, let go, from 1"));
        }

        [Test]
        public void ForMystechTheViewTurnsToOneWhoIsRefusedToo()
        {
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(1, 5) };
            stage.Ground.Blocked.Add("1-2");
            stage.Press("2 TAB 4 1 2");
            Assert.That(stage.Aim, Is.EqualTo("Refused kindly Vex"));
            Assert.That(stage.Viewed, Does.EndWith("let go, from 1, at 2"));
            stage.Press("3");
            stage.Ground.Views.Clear();
            stage.Press("2 9");
            Assert.That(stage.Viewed, Is.EqualTo("at 2"), "he counts as the last too");
        }

        [Test]
        public void SomebodyDyingIsTheLastToo()
        {
            stage.Gnaw.Member.Health = 0f;
            stage.Press("3 1");
            stage.Point(18, 370);
            stage.Press("9");
            Assert.That(stage.Viewed, Is.EqualTo("from 1, at 4"));
        }

        [Test]
        public void SoIsOneForWhomThereIsNothing()
        {
            stage.Press("3 3 2");
            stage.Ground.Views.Clear();
            stage.Press("9");
            Assert.That(stage.Viewed, Is.EqualTo("at 2"));
        }

        [Test]
        public void WhileSomebodyIsLaidOpenNothingCanBeChosen()
        {
            stage.Battle.Turn = Turn.Skill(stage.Vex, stage.Gnaw, stage.Data.Add("Peek", "effect=calm:1;see_hp:1"));
            stage.Frame();
            Assert.That(stage.Shown, Is.Empty);
            foreach (string key in new[] { "TAB", "MOUSE2", "MOUSE1", "ENTER", "ESCAPE", "3" })
            {
                Assert.That(stage.Choice.Press(key), Is.True, key);
                stage.Frame();
            }

            stage.Hold(500, 450);
            Assert.That(stage.Choice.Asked, Is.EqualTo(stage.Oda));
            Assert.That(stage.Asked + stage.Heard + stage.Viewed, Is.Empty);
            stage.Battle.Turn = null;
            stage.Release();
            stage.PointAway();
            stage.Order(1);
            stage.Point(18, 370);
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda"), "the last number was pressed, and there is no third enemy");
        }

        [Test]
        public void OtherTurnsDoNotStopAChoice()
        {
            stage.Battle.Turn = Turn.Skill(stage.Vex, stage.Gnaw, stage.Data.Find("Jab"));
            stage.Hold(300, 100);
            Assert.That(stage.Shown, Does.StartWith("icon_choice_beat_norm 12,363"));
            stage.Release();
            stage.Battle.Turn = Turn.Strike(stage.Vex, stage.Gnaw);
            stage.Order(1);
            Assert.That(stage.Choice.IsAiming, Is.True);
        }
    }
}
