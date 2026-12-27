using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>
    /// Who is asked when somebody dies, loses his gauge or his will, or leaves, also in the middle of a choice.
    /// </summary>
    [TestFixture]
    public sealed class ChoiceReadyTests
    {
        private ChoiceStage stage;

        private string Asked => stage.Choice.Asked?.Member.Name ?? "nobody";

        [SetUp]
        public void SetUp() => stage = new ChoiceStage();

        [Test]
        public void WhoDiesWithAFullGaugeIsAskedAllTheSame()
        {
            stage.Oda.Member.Health = 0f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("Oda"));
            Assert.That(stage.Shown, Is.Empty, "he has no commands");
            stage.Press("1");
            Assert.That(stage.Shown, Does.StartWith("monster_icons/gnaw_normal 12,363"), "but his keys work");
            stage.Press("ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Attack Oda Gnaw"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ThePointerOrTabLeadsOnToOneWhoLives(bool isByPointer)
        {
            stage.Oda.Member.Health = 0f;
            stage.Frame();
            if (isByPointer)
            {
                stage.Point(500, 450);
            }
            else
            {
                stage.Press("TAB");
            }

            Assert.That(Asked, Is.EqualTo("Tam"));
            stage.PointAway();
            Assert.That(Asked, Is.EqualTo("Tam"), "he stays it");
            Assert.That(stage.Shown, Does.StartWith("icon_choice_beat_norm 432,363"));
            stage.Point(100, 450);
            Assert.That(Asked, Is.EqualTo("Tam"), "the dead one is not asked by the pointer");
        }

        [Test]
        public void WhoDiesWithoutAFullGaugeIsNotAsked()
        {
            stage.Oda.Member.Health = 0f;
            stage.Oda.Gauge = 0.5f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("Tam"));
        }

        [TestCase("nuts")]
        [TestCase("psyslave")]
        public void WhoHasNoWillOfHisOwnHasNoCommandsUp(string effect)
        {
            stage.Oda.Effects.Add(new EffectOn(effect, 1f, false));
            stage.Point(18, 370);
            Assert.That(Asked, Is.EqualTo("Oda"));
            Assert.That(stage.Shown + stage.Choice.Help, Is.Empty);
            stage.Press("3");
            Assert.That(stage.Shown, Does.StartWith("UseItemList 10,367"), "but his keys work");
        }

        [Test]
        public void WhoLosesHisGaugeInAChoiceLeavesItToTheNext()
        {
            stage.Press("3");
            stage.Oda.Gauge = 0f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("Tam"));
            Assert.That(stage.Shown, Is.EqualTo("UseItemList 430,367 200x36|  2 Salve| 11 Bomb"));
            Assert.That(stage.Asked, Is.EqualTo("for Oda"));
            stage.Press("1 ENTER");
            Assert.That(stage.Asked, Is.EqualTo("for Oda, Item Tam Oda Salve"));
            Assert.That(stage.Viewed, Is.EqualTo("from 1, let go"));
        }

        [Test]
        public void AnAimStaysWhenItGoesToTheNext()
        {
            stage.Order(1);
            stage.Point(18, 370);
            stage.PointAway();
            stage.Oda.Gauge = 0f;
            stage.Frame();
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw"));
            stage.Point(438, 370);
            Assert.That(stage.Choice.Help, Is.EqualTo("AttackWith, Tam, Gnaw, Stick"), "with the weapon taken before");
        }

        [Test]
        public void WhenNobodyIsLeftForAChoiceItIsGivenUp()
        {
            stage.Press("1");
            stage.Oda.Gauge = stage.Tam.Gauge = 0f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("nobody"));
            Assert.That(stage.Asked, Is.EqualTo("for Oda, for nobody"));
            Assert.That(stage.News, Is.EqualTo("SelectionAborted"));
            Assert.That(stage.Viewed, Does.EndWith("let go"));
            Assert.That(stage.Choice.IsAiming, Is.False);
            Assert.That(stage.Shown, Is.Empty);
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
        }

        [Test]
        public void AfterASwapTheGaugesAtTheStartOfTheBattleCount()
        {
            stage.Swap(stage.Vex, "Rue");
            stage.Oda.Gauge = 0f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("Tam"));
            stage.Tam.Member.Health = 0f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("Rue"), "the third place was that of Tam, who died with a full gauge");
        }

        [Test]
        public void ANewBattleGoesByItsOwnGauges()
        {
            Fighter dead = stage.Tam;
            dead.Member.Health = 0f;
            stage.Oda.Gauge = 0f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("Tam"));
            stage = new ChoiceStage();
            stage.Oda.Gauge = stage.Tam.Gauge = 0f;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("nobody"));
        }

        [Test]
        public void OneWithoutASpotIsNotAskedAndHidesThoseBehindHim()
        {
            stage.Oda.Spot = null;
            stage.Frame();
            Assert.That(Asked, Is.EqualTo("nobody"));
            Assert.That(stage.Shown, Is.Empty);
            stage.Point(500, 450);
            Assert.That(Asked, Is.EqualTo("Tam"));
        }
    }
}
