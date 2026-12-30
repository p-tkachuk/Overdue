using System.Linq;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>For whom it is chosen, and how a choice ends that nobody has finished.</summary>
    [TestFixture]
    public sealed class ChoiceAskedTests
    {
        private ChoiceStage stage;

        private string Asked => stage.Choice.Asked?.Member.Name ?? "nobody";

        [SetUp]
        public void SetUp() => stage = new ChoiceStage();

        [Test]
        public void TheLeaderIsTheFirstOfTheParty()
        {
            Assert.That(stage.Choice.Party.Select(one => one.Member.Name), Is.EqualTo(new[] { "Oda", "Vex", "Tam" }));
            Assert.That(Asked, Is.EqualTo("Oda"));
        }

        [TestCase(1, "icon_choice_beat_norm 222,363")]
        [TestCase(2, "icon_choice_beat_norm 117,363")]
        [TestCase(3, "icon_choice_beat_norm 12,363")]
        public void ThePlaquesGoByHowManyThereAre(int members, string first)
        {
            stage = new ChoiceStage(members: members);
            Assert.That(stage.Shown.Split(", ").First(), Is.EqualTo(first));
        }

        [Test]
        public void WithoutAnybodyWhoCanChooseNothingIsUp()
        {
            stage.Oda.Gauge = stage.Tam.Gauge = 0f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("nobody"));
            Assert.That(stage.Shown, Is.Empty);
            Assert.That(stage.Choice.Press("1"), Is.True);
            Assert.That(stage.Heard, Is.Empty);
        }

        [TestCase(430, 363, "Tam")]
        [TestCase(630, 497, "Tam")]
        [TestCase(429, 363, "Oda")]
        [TestCase(631, 497, "Oda")]
        [TestCase(430, 362, "Oda")]
        [TestCase(430, 498, "Oda")]
        [TestCase(300, 450, "Oda")]
        public void PointingAtAPlaqueAsksHimIfHeCanChoose(int x, int y, string asked)
        {
            stage.Point(x, y);
            Assert.That(Asked, Is.EqualTo(asked));
            stage.PointAway();
            Assert.That(Asked, Is.EqualTo(asked));
        }

        [Test]
        public void APointerThatIsForSomethingElseAsksNobody()
        {
            stage.Point(300, 450);
            stage.Vex.Gauge = 1f;
            stage.Frame(false);
            Assert.That(Asked, Is.EqualTo("Oda"));
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("Vex"));
        }

        [Test]
        public void HeStaysAskedAsLongAsHeCanChoose()
        {
            stage.Oda.Gauge = 0f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("Tam"));
            stage.Oda.Gauge = 1f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("Tam"));
            stage.Tam.Gauge = 0f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("Oda"));
        }

        [Test]
        public void WhileAChoiceGoesOnNobodyElseIsAsked()
        {
            stage.Order(1);
            stage.Point(500, 480);
            Assert.That(Asked, Is.EqualTo("Oda"));
            Assert.That(stage.Choice.IsAiming, Is.True);
        }

        [Test]
        public void AChoiceThatSomethingElseEndsIsOver()
        {
            stage.Press("1");
            stage.Battle.Choosing = null;
            stage.Oda.Gauge = 0f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("Tam"));
            Assert.That(stage.Shown, Does.StartWith("icon_choice_beat_norm 432,363"));
            Assert.That(stage.Choice.IsAiming, Is.False);
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Asked, Is.EqualTo("for Oda"));
            Assert.That(stage.Viewed, Is.EqualTo("from 1, at 4, let go"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheAimedSpotGoesWithTheChoice(bool isBegunAnew)
        {
            stage.Press("2");
            Assert.That(stage.Aim, Is.EqualTo("Open spot 6"));
            stage.Battle.Choosing = null;
            if (isBegunAnew)
            {
                stage.Begin();
            }

            stage.Frame();
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
        }

        [Test]
        public void AfterATurnIsChosenNobodyIsAskedUntilTheNextFrame()
        {
            stage.Order(1);
            stage.Hold(18, 370);
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Attack Oda Gnaw"));
            Assert.That(Asked, Is.EqualTo("nobody"));
            Assert.That(stage.Shown, Is.Empty);
            stage.Release();
            Assert.That(Asked, Is.EqualTo("Tam"));
        }

        [TestCase(Phase.Opening)]
        [TestCase(Phase.Closing)]
        public void OnlyInAFightCanAnythingBeChosen(Phase phase)
        {
            stage.Press("1 1");
            Assert.That(stage.Choice.Help, Is.Not.Empty);
            stage.Battle.Phase = phase;
            stage.Frame();
            Assert.That(stage.Viewed, Does.EndWith("let go"));
            Assert.That(stage.Asked, Is.EqualTo("for Oda"), "the course does not hear of it");
            Assert.That(Asked, Is.EqualTo("nobody"));
            Assert.That(stage.Shown, Is.Empty);
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Choice.Help, Is.Empty);
            Assert.That(stage.Choice.IsAiming, Is.False);
            Assert.That(stage.Board.WasPointers, Is.False);
            Assert.That(stage.Choice.Press("1"), Is.False);
            Assert.That(stage.Choice.Press("TAB"), Is.False);
            stage.Oda.Member.Bouge = 0f;
            stage.Frame(seconds: 0.1f);
            Assert.That(stage.Choice.ShownBouge[0], Is.EqualTo(20f), "the bar stands still");
        }

        [Test]
        public void WhileTheOthersAreStillArrivingItIsAsInAFight()
        {
            stage.Oda.Gauge = stage.Tam.Gauge = 0.95f;
            stage.Oda.Member.Bouge = 0f;
            stage.Battle.Phase = Phase.Arriving;
            stage.Frame(seconds: 0.1f);
            Assert.That(stage.Choice.ShownBouge[0], Is.EqualTo(17f).Within(0.001f));
            Assert.That(stage.Board.WasPointers, Is.True);
            Assert.That(stage.Choice.Press("2"), Is.True);
            Assert.That(stage.Choice.Press("TAB"), Is.True);
            Assert.That(Asked, Is.EqualTo("nobody"));
            Assert.That(stage.Asked + stage.Heard + stage.Viewed, Is.Empty);
            stage.Oda.Gauge = 1f;
            stage.Order(1);
            stage.Point(18, 370);
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Attack Oda Nib"), "2 is the last number");
        }

        [Test]
        public void ANewBattleForgetsWhatWasBeingChosen()
        {
            stage.Order(5);
            stage.ClickRow(1, 3);
            stage.Press("1");
            stage.Battle.Choosing = null;
            stage.Battle.Fighters.Remove(stage.Gnaw);
            stage.Begin();
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Choice.IsAiming, Is.False);
            Assert.That(stage.Choice.Help, Is.Empty);
            Assert.That(stage.Choice.Icons, Is.EqualTo(new[] { stage.Nib }));
            stage.Press("5");
            Assert.That(stage.Shown, Does.StartWith("BattleSkills").And.Not.Contain("*"));
        }

        [Test]
        public void WhenThePartyChangesInAChoiceNobodyIsTold()
        {
            stage.Point(18, 370);
            stage.Press("1");
            stage.Battle.Choosing = null;
            stage.Begin();
            Assert.That(stage.Asked, Is.EqualTo("for Oda"));
            Assert.That(stage.Viewed, Does.Not.Contain("let go"));
            Assert.That(stage.Shown, Does.StartWith("icon_choice_beat_lite 12,363"));
            Assert.That(stage.Choice.Help, Is.EqualTo("SelectBeatAttack"), "the pointer comes anew");
        }

        [Test]
        public void WhatTheKeysMeantIsKeptForTheNextBattle()
        {
            stage.Press("2 3");
            stage.Battle.Choosing = null;
            stage.Begin();
            stage.Order(1);
            stage.Point(18, 370);
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, for Oda, Attack Oda Tam"));
        }

        [Test]
        public void BeforeABattleThereIsNothing()
        {
            var ground = new ChoiceGround();
            var data = new ChoiceData();
            var board = new ChoiceBoard(new Showing.Pointer());
            var choice = new PlayersChoice(
                board, new Showing.Pointer(), ground, ground, data, data, data, data, ground, data, ground,
                new Timing.Clock(), new Settings.Choices());
            choice.Frame(true);
            Assert.That(board.WasPointers, Is.False);
            Assert.That(choice.Press("1"), Is.False);
            Assert.That(choice.Asked, Is.Null);
        }
    }
}
