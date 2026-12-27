using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>
    /// After a choice that could not be done: the targets are still up while the time goes on, so that anything can
    /// happen meanwhile, also a look at somebody.
    /// </summary>
    [TestFixture]
    public sealed class ChoiceFailedTests
    {
        private const string FAILED = "for Oda, for nobody";

        private ChoiceStage stage;

        // There was a power as he chose it, and there is none any more at the end.
        [SetUp]
        public void SetUp()
        {
            stage = new ChoiceStage();
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(2, 10) };
            stage.Begin();
            stage.Order(4);
            stage.ClickRow(1, 1);
            stage.PointAway();
            stage.Data.SpellPowers.Clear();
            stage.Click(18, 370);
            stage.PointAway();
        }

        [Test]
        public void ItCanBeChosenAgainUntilItCanBeDone()
        {
            Assert.That(stage.Heard, Is.EqualTo("select, error, select"));
            stage.Click(18, 370);
            Assert.That(stage.Heard, Is.EqualTo("select, error, select, error, select"));
            Assert.That(stage.Asked, Is.EqualTo(FAILED));
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(1, 5) };
            stage.PointAway();
            stage.Click(51, 370);
            Assert.That(stage.Asked, Is.EqualTo(FAILED + ", Mystech Oda Nib row 0 times 1"));
            Assert.That(stage.Viewed, Is.EqualTo("from 1, at 4, let go, at 4, at 5"), "it is let go once");
            Assert.That(stage.News, Is.Empty);
        }

        [Test]
        public void AClickIsHeardAlsoWhenNobodyIsAsked()
        {
            stage.Point(18, 370);
            stage.Oda.Gauge = stage.Tam.Gauge = 0f;
            stage.Frame();
            stage.Hold(18, 370);
            Assert.That(stage.Heard, Is.EqualTo("select, error, select, select"));
            Assert.That(stage.Asked, Is.EqualTo(FAILED));
        }

        [Test]
        public void ItIsAimedForWhoeverIsAskedThen()
        {
            stage.Oda.Gauge = 0f;
            stage.Frame();
            Assert.That(stage.Shown, Does.StartWith("monster_icons/gnaw_normal 432,363"));
            stage.Point(438, 370);
            Assert.That(stage.Choice.Help, Is.EqualTo("UseMystechDeviceOnEnemy, Tam, the Charm, Gnaw"));
        }

        [Test]
        public void WithoutAnybodyWhoIsAskedTheTargetsStayWhereTheyWere()
        {
            stage.Point(18, 370);
            stage.PointAway();
            string shown = stage.Shown;
            stage.Oda.Gauge = stage.Tam.Gauge = 0f;
            stage.Frame();
            Assert.That(stage.Choice.Asked, Is.Null);
            Assert.That(stage.Choice.IsAiming, Is.True);
            Assert.That(stage.Shown, Is.EqualTo(shown).And.StartsWith("monster_icons/gnaw_normal 12,363"));
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw"), "what was aimed at stays");
            stage.Press("2 ENTER");
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw"));
            stage.Point(51, 370);
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Choice.Help, Is.EqualTo("UndefinedHotButton"));
            Assert.That(stage.Viewed, Does.EndWith("at 5"));
            stage.Hold(51, 370);
            Assert.That(stage.Asked, Is.EqualTo(FAILED));
            stage.Release();
            stage.Tam.Gauge = 1f;
            stage.Frame();
            Assert.That(stage.Choice.Asked, Is.EqualTo(stage.Tam));
            Assert.That(stage.Shown, Does.StartWith("monster_icons/gnaw_normal 432,363"));
        }

        [TestCase("1", "Open Gnaw", "Nowhere")]
        [TestCase("2", "Refused Nib", "Refused Nib")]
        public void ALookAtSomebodyEndsAnOpenAimAndNoOther(string number, string before, string after)
        {
            stage.Ground.Blocked.Add("1-5");
            stage.Press(number);
            Assert.That(stage.Aim, Is.EqualTo(before));
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(1, 5) };
            Look();
            Assert.That(stage.Choice.IsAiming, Is.False);
            Assert.That(stage.Shown, Is.Empty);
            Assert.That(stage.Aim, Is.EqualTo(after));
            stage.Press("ENTER 1");
            Assert.That(stage.Asked, Is.EqualTo(FAILED));
            stage.Battle.Turn = null;
            stage.Frame();
            Assert.That(stage.Choice.IsAiming, Is.True);
            Assert.That(stage.Aim, Is.EqualTo(after));
        }

        [Test]
        public void GoingBackDuringALookLeavesTheTargets()
        {
            stage.Ground.Blocked.Add("1-5");
            stage.Press("2");
            Look();
            stage.Press("TAB");
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            stage.Battle.Turn = null;
            stage.Frame();
            Assert.That(stage.Choice.IsAiming, Is.True);
            Assert.That(stage.Choice.Asked, Is.EqualTo(stage.Oda));
            Assert.That(stage.Asked + stage.News, Is.EqualTo(FAILED));
            stage.Press("1");
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw"), "the device is still taken");
        }

        private void Look()
        {
            stage.Battle.Turn = Turn.Skill(stage.Vex, stage.Gnaw, stage.Data.Add("Peek", "effect=see_hp:1"));
            stage.Frame();
        }
    }
}
