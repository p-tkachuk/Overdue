using NUnit.Framework;
using Overdue.Battles;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The commands: which are there, which are dim, and what a click on them does.</summary>
    [TestFixture]
    public sealed class ChoiceCommandTests
    {
        private const string USUAL = "beat_norm 12, move_norm 45, item_norm 78, mystech_norm 111, skill_norm 144";

        private static readonly Deed[] ALL =
            { Deed.Attack, Deed.Move, Deed.Item, Deed.Mystech, Deed.Skill, Deed.Use };

        private ChoiceStage stage;

        private string Commands => stage.Shown.Replace("icon_choice_", string.Empty).Replace(",363", string.Empty);

        [SetUp]
        public void SetUp() => stage = new ChoiceStage();

        [TestCase("", "", USUAL)]
        [TestCase("beat_allowed=1 mystech_allowed=1", "", USUAL)]
        [TestCase("beat_allowed=0", "", "move_norm 45, item_norm 78, mystech_norm 111, skill_norm 144")]
        [TestCase("beat_allowed=00 mystech_allowed=0.5", "", "move_norm 45, item_norm 78, skill_norm 144")]
        [TestCase("beat_allowed mystech_allowed=no", "", USUAL)]
        [TestCase("mystech_allowed=0", "", "beat_norm 12, move_norm 45, item_norm 78, skill_norm 144")]
        [TestCase("", "1 event_use=lever", USUAL + ", action_norm 177")]
        [TestCase("", "10 event_use=lever", USUAL + ", action_dark 177")]
        public void WhatTheBattleHasIsThere(string arena, string spots, string commands)
        {
            stage = new ChoiceStage(arena, spots);
            Assert.That(Commands, Is.EqualTo(commands));
        }

        [Test]
        public void WithoutADeviceThereIsNoMystech()
        {
            stage.Oda.Member.Worn.RemoveAt(1);
            stage.Frame();
            Assert.That(Commands, Is.EqualTo("beat_norm 12, move_norm 45, item_norm 78, skill_norm 144"));
        }

        [Test]
        public void WhatIsBarredIsDim()
        {
            stage = new ChoiceStage(spots: "1 event_use=lever");
            stage.Battle.Barred.UnionWith(ALL);
            stage.Frame();
            Assert.That(Commands, Is.EqualTo(USUAL.Replace("norm", "dark") + ", action_dark 177"));
        }

        [Test]
        public void WithoutASpotToStepToMoveIsDim()
        {
            stage.Vex.Spot = stage.Battle.SpotOf(6);
            stage.Frame();
            Assert.That(Commands, Is.EqualTo(USUAL));
            stage.Nib.Spot = stage.Battle.SpotOf(7);
            stage.Frame();
            Assert.That(Commands, Is.EqualTo(USUAL.Replace("move_norm", "move_dark")));
        }

        [Test]
        public void ItemsGoByWhetherAnythingHasAnEffect()
        {
            stage.Things.RemoveAt(2);
            stage.Things.RemoveAt(0);
            stage.Frame();
            Assert.That(Commands, Is.EqualTo(USUAL.Replace("item_norm", "item_dark")));
            stage.Data.Add("Ring", "type=aux effect=add_hp:1");
            stage.Things.Add(new Thing("Ring"));
            stage.Frame();
            Assert.That(Commands, Is.EqualTo(USUAL));
        }

        [TestCase(10f, "skill_norm")]
        [TestCase(9.9f, "skill_dark")]
        public void SkillsGoByWhatHeCanPay(float bouge, string skill)
        {
            stage.SetBouge(bouge);
            Assert.That(Commands, Is.EqualTo(USUAL.Replace("skill_norm", skill)));
        }

        [Test]
        public void TheBarRunsToHisBougeAndSkillsAreDimByIt()
        {
            stage.Oda.Member.Bouge = 0f;
            stage.Frame(seconds: 0.1f);
            Assert.That(stage.Choice.ShownBouge, Is.EqualTo(new[] { 17f, 0f, 0f }).Within(0.001f));
            Assert.That(Commands, Is.EqualTo(USUAL));
            stage.Order(5);
            Assert.That(stage.Heard + stage.Asked, Is.EqualTo("error"));
            stage.Oda.Member.Bouge = 18f;
            stage.Frame(seconds: 0.1f);
            Assert.That(stage.Choice.ShownBouge[0], Is.EqualTo(18f));
            stage.Oda.Member.MostBouge = 50f;
            stage.Oda.Member.Bouge = 50f;
            stage.Frame(seconds: 0.1f);
            Assert.That(stage.Choice.ShownBouge[0], Is.EqualTo(19.5f).Within(0.001f), "by what he can have at most");
        }

        [Test]
        public void TheBarIsEmptyAtFirstHoweverMuchHeHas()
        {
            stage.Begin(isWaiting: false);
            Assert.That(stage.Choice.ShownBouge, Is.EqualTo(new[] { 0.3f, 0f, 0f }).Within(0.001f));
            Assert.That(Commands, Is.EqualTo(USUAL.Replace("skill_norm", "skill_dark")));
        }

        [TestCase(12, "beat", "SelectBeatAttack")]
        [TestCase(45, "move", "SelectMovement")]
        [TestCase(78, "item", "SelectUseItem")]
        [TestCase(111, "mystech", "SelectMystech")]
        [TestCase(144, "skill", "SelectSkill")]
        [TestCase(177, "action", "SelectAction")]
        public void HeIsToldWhatHePointsAt(int x, string word, string help)
        {
            stage = new ChoiceStage(spots: "1 event_use=lever");
            stage.Point(x, 363);
            Assert.That(stage.Choice.Help, Is.EqualTo(help));
            Assert.That(Commands, Does.Contain($"{word}_lite {x}"));
            stage.PointAway();
            Assert.That(stage.Choice.Help, Is.Empty);
        }

        [TestCase(1, "monster_icons/gnaw_normal 12,363", true)]
        [TestCase(2, "icon_choice_move_norm 10,363", false)]
        [TestCase(3, "UseItemList 10,367 200x36|", false)]
        [TestCase(5, "BattleSkills 10,355 200x48|", false)]
        public void AClickLeadsOn(int command, string shown, bool isAiming)
        {
            stage.Order(command);
            Assert.That(stage.Shown, Does.StartWith(shown));
            Assert.That(stage.Choice.IsAiming, Is.EqualTo(isAiming));
            Assert.That(stage.Asked, Is.EqualTo("for Oda"));
            Assert.That(stage.Heard, Is.EqualTo("select"));
            Assert.That(stage.Viewed, Does.StartWith("from 1"));
        }

        [Test]
        public void WhatIsAtHisSpotIsUsedAtOnce()
        {
            stage = new ChoiceStage(spots: "1 event_use=lever");
            stage.Order(6);
            Assert.That(stage.Asked, Is.EqualTo("Use Oda 1"));
            Assert.That(stage.Heard, Is.EqualTo("select"));
            Assert.That(stage.Viewed, Is.Empty);
            Assert.That(stage.Choice.Asked, Is.EqualTo(stage.Tam));
        }

        [TestCase("1", "monster_icons/gnaw_normal")]
        [TestCase("2", "icon_choice_move_norm 10,363")]
        [TestCase("3", "UseItemList")]
        [TestCase("4", "MystechLevelList")]
        [TestCase("5", "BattleSkills")]
        public void ItsNumberStartsACommandThatIsDimOrNotThere(string key, string shown)
        {
            stage = new ChoiceStage("beat_allowed=0 mystech_allowed=0");
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(1, 5) };
            stage.Begin();
            stage.Battle.Barred.UnionWith(ALL);
            stage.Frame();
            stage.Press(key);
            Assert.That(stage.Shown, Does.StartWith(shown));
            Assert.That(stage.Heard, Is.EqualTo("select"));
            Assert.That(stage.Asked, Is.EqualTo("for Oda"));
            Assert.That(stage.Viewed, Does.StartWith("from 1"));
        }

        [TestCase("2")]
        [TestCase("5")]
        [TestCase("6")]
        public void WhatCannotBeDoneAtAllFails(string key)
        {
            stage = new ChoiceStage(spots: "10 event_use=lever");
            stage.Nib.Spot = stage.Battle.SpotOf(7);
            stage.Vex.Spot = stage.Battle.SpotOf(6);
            stage.SetBouge(9f);
            stage.Press(key);
            Assert.That(stage.Heard, Is.EqualTo("error"));
            Assert.That(stage.Asked + stage.Viewed, Is.Empty);
            Assert.That(stage.Shown, Does.StartWith("icon_choice_beat_norm"));
        }

        [Test]
        public void AnIconIsDarkRightAfterAClick()
        {
            stage.Ground.Far.Add("1-4");
            stage.Order(1);
            stage.Point(18, 370);
            Assert.That(stage.Shown, Does.StartWith("monster_icons/gnaw_lite 12,363"));
            stage.Hold(18, 370);
            Assert.That(stage.Shown, Does.StartWith("monster_icons/gnaw_dark 12,363"));
        }
    }
}
