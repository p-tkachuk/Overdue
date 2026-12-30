using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Mystech;

namespace Overdue.Tests
{
    /// <summary>The icons of the enemies and the faces, who can be a target, and what is said of him.</summary>
    [TestFixture]
    public sealed class ChoiceTargetTests
    {
        private const string FACES = "character_oda_plaque_norm 10,397 64x64, character_vex_plaque_norm 220,397 64x64, "
            + "character_tam_plaque_norm 430,397 64x64";

        private const int GNAW = 1;
        private const int NIB = 2;

        private ChoiceStage stage;

        private string Icons => string.Join(" ", stage.Choice.Icons.Select(one => one?.Member.Name ?? "-"));

        [SetUp]
        public void SetUp()
        {
            stage = new ChoiceStage(spots: "5 nontarget");
            stage.Data.SpellPowers[0] = new[] { ChoiceData.Power(2, 10) };
        }

        [Test]
        public void EnemiesHaveIconsAndTheyHaveFaces()
        {
            stage.Order(1);
            Assert.That(
                stage.Shown, Is.EqualTo($"monster_icons/gnaw_normal 12,363, monster_icons/nib_normal 45,363, {FACES}"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ADyingEnemyKeepsHisIconAndOneWhoIsGoneHisPlace(bool staysLying)
        {
            stage.Order(1);
            stage.Gnaw.Member.Health = 0f;
            stage.Tam.Member.Health = 0f;
            stage.Frame();
            Assert.That(
                stage.Shown,
                Is.EqualTo($"monster_icons/gnaw_normal 12,363, monster_icons/nib_normal 45,363, {FACES}"));
            if (staysLying)
            {
                stage.Gnaw.Body.Stops = Levels.Stops.Nothing;
            }
            else
            {
                stage.Battle.Fighters.Remove(stage.Gnaw);
            }

            stage.Frame();
            Assert.That(
                stage.Shown, Is.EqualTo($"monster_icons/dead_dark 12,363, monster_icons/nib_normal 45,363, {FACES}"));
            Assert.That(Icons, Is.EqualTo("- Nib"));
        }

        [Test]
        public void WhenThePartyChangesOneWhoStaysLyingHasAPlaceAgain()
        {
            stage.Gnaw.Member.Health = 0f;
            stage.Gnaw.Body.Stops = Levels.Stops.Nothing;
            stage.Frame();
            Assert.That(Icons, Is.EqualTo("- Nib"));
            stage.Begin();
            Assert.That(Icons, Is.EqualTo("Gnaw Nib"));
            stage.Press("1");
            Assert.That(stage.Shown, Does.StartWith("monster_icons/gnaw_normal 12,363"));
            stage.Battle.Fighters.Remove(stage.Gnaw);
            stage.Begin();
            Assert.That(Icons, Is.EqualTo("Nib"));
        }

        [Test]
        public void WhoComesTakesTheFirstPlaceThatIsFree()
        {
            stage.Enemy("Post", 10, "notarget");
            Fighter rax = stage.Enemy("Rax", 11);
            stage.Frame();
            Assert.That(Icons, Is.EqualTo("Gnaw Nib Rax"));
            stage.Battle.Fighters.Remove(stage.Nib);
            stage.Battle.Fighters.Remove(rax);
            stage.Frame();
            Assert.That(Icons, Is.EqualTo("Gnaw - -"));
            stage.Gnaw.Member.Health = 0f;
            stage.Enemy("Lop", 11);
            stage.Frame();
            Assert.That(Icons, Is.EqualTo("Gnaw Lop -"));
        }

        [Test]
        public void ThereAreSixIconsAtMost()
        {
            for (int more = 1; more <= 6; more++)
            {
                stage.Enemy($"R{more}", 9 + more);
            }

            stage.Frame();
            Assert.That(Icons, Is.EqualTo("Gnaw Nib R1 R2 R3 R4"));
            stage.Battle.Fighters.Remove(stage.Nib);
            stage.Frame();
            Assert.That(Icons, Is.EqualTo("Gnaw R5 R1 R2 R3 R4"));
        }

        [TestCase("Stick", "", GNAW, "Open Gnaw", "AttackWith, Oda, Gnaw, Stick")]
        [TestCase("Stick", "blocked", GNAW, "Open Gnaw", "AttackWith, Oda, Gnaw, Stick")]
        [TestCase("Stick", "far", GNAW, "TooFar Gnaw", "IsOutOfRange, Oda, Gnaw")]
        [TestCase("Bow", "far", GNAW, "Open Gnaw", "AttackWith, Oda, Gnaw, Bow")]
        [TestCase("Bow", "blocked", GNAW, "NotClear Gnaw", "IsOutOfRange, Oda, Gnaw")]
        [TestCase("Bow", "blocked", NIB, "Refused Nib", "IsOutOfRange, Oda, Nib")]
        [TestCase("", "", GNAW, "Nowhere", "UndefinedHotButton")]
        public void AStrikeGoesByTheWeapon(string weapon, string way, int place, string aim, string help)
        {
            stage.Oda.Member.Worn.RemoveAt(0);
            if (weapon.Length > 0)
            {
                stage.Oda.Member.Worn.Add(new Stories.Thing(weapon));
            }

            SetWay(way);
            stage.Order(1);
            stage.Point((33 * place) - 15, 370);
            Assert.That(stage.Aim, Is.EqualTo(aim));
            Assert.That(stage.Choice.Help, Is.EqualTo(help));
        }

        [Test]
        public void WithoutAWeaponTheViewTurnsAllTheSame()
        {
            stage.Oda.Member.Worn.RemoveAt(0);
            stage.Order(1);
            stage.Point(230, 400);
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Choice.Help, Is.EqualTo("UndefinedHotButton"));
            Assert.That(stage.Viewed, Is.EqualTo("from 1, at 2"));
        }

        [Test]
        public void NoneOfThePartyIsStruck()
        {
            stage.Order(1);
            stage.Point(220, 397);
            Assert.That(stage.Aim, Is.EqualTo("Refused Vex"));
            Assert.That(stage.Choice.Help, Is.EqualTo("CantAttackWith, Oda, Vex, Stick"));
            stage.Point(283, 460);
            Assert.That(stage.Shown, Does.Contain("character_vex_plaque_lite"));
        }

        [TestCase("Salve", 0, "Open kindly Vex", "ClickToUseOn, Oda, Salve, Vex")]
        [TestCase("Salve", GNAW, "Refused kindly Gnaw", "CantUseOn, Oda, Salve, Gnaw")]
        [TestCase("Bomb", 0, "Refused Vex", "CantUseOn, Oda, Bomb, Vex")]
        [TestCase("Bomb", GNAW, "Open Gnaw", "ClickToUseOn, Oda, Bomb, Gnaw")]
        [TestCase("Quake", 0, "Open Oda Vex", "ClickToUseOn, Oda, Quake, Vex")]
        [TestCase("Quake", GNAW, "Open Gnaw Nib", "ClickToUseOn, Oda, Quake, Gnaw")]
        [TestCase("Jab", 0, "Refused Vex", "CantDoOn, Oda, Jab, Vex")]
        [TestCase("Jab", GNAW, "Refused Gnaw", "NoLineOfSightToAimed, Oda, Gnaw")]
        [TestCase("Jab", NIB, "Open Nib", "ClickToDoOn, Oda, Jab, Nib")]
        [TestCase("Mend", 0, "Open kindly Oda Vex", "ClickToDoOn, Oda, Mend, Vex")]
        [TestCase("Mend", GNAW, "Refused kindly Gnaw Nib", "CantDoOn, Oda, Mend, Gnaw")]
        [TestCase("Storm", GNAW, "Open Gnaw Nib", "ClickToDoOn, Oda, Storm, Gnaw")]
        [TestCase("Storm", 0, "Refused Oda Vex", "CantDoOn, Oda, Storm, Vex")]
        [TestCase("Rest", 0, "Refused Vex", "CantDoOn, Oda, Rest, Vex")]
        public void AThingOrASkillGoesByItsRecord(string what, int place, string aim, string help)
        {
            SetWay("blocked far");
            stage.Tam.Member.Health = 0f;
            Take(what);
            stage.Point(place == 0 ? 230 : (33 * place) - 15, place == 0 ? 400 : 370);
            Assert.That(stage.Aim, Is.EqualTo(aim));
            Assert.That(stage.Choice.Help, Is.EqualTo(help));
        }

        [TestCase("Salve", "Refused kindly Vex", "CantUseOn, Oda, Salve, Vex")]
        [TestCase("Mend", "Refused kindly Oda Vex Tam", "CantDoOn, Oda, Mend, Vex")]
        public void WhatIsOfNoUseIsRefused(string what, string aim, string help)
        {
            stage.Ground.Useless.Add($"{what} Vex");
            Take(what);
            stage.Point(230, 400);
            Assert.That(stage.Aim, Is.EqualTo(aim));
            Assert.That(stage.Choice.Help, Is.EqualTo(help));
        }

        [Test]
        public void HeCanDoToHimselfWhatIsForHim()
        {
            Take("Rest");
            stage.Point(20, 400);
            Assert.That(stage.Aim, Is.EqualTo("Open Oda"));
        }

        [Test]
        public void AnAreaTakesInTheLivingWhoHaveIcons()
        {
            stage.Enemy("Post", 10, "notarget");
            stage.Enemy("Rax", 11);
            stage.Gnaw.Member.Health = 0f;
            Take("Storm");
            stage.Point(51, 370);
            Assert.That(stage.Aim, Is.EqualTo("Open Nib Rax"));
            Assert.That(stage.Mark, Is.EqualTo("icon 1, no face, all"));
            stage.Point(230, 400);
            Assert.That(stage.Mark, Is.EqualTo("no icon, face 1, all"));
            stage.Hold(51, 370);
            Assert.That(stage.Asked, Does.EndWith("Skill Oda Nib Storm"));
            Assert.That(stage.Mark, Is.EqualTo("no icon, no face"), "it ends with the skill");
        }

        [Test]
        public void MystechReachesHimselfAlsoWhenHeIsHidden()
        {
            stage = new ChoiceStage(spots: "1 nontarget");
            stage.Press("4 1");
            stage.Point(20, 400);
            Assert.That(stage.Aim, Is.EqualTo("Open kindly Oda"));
        }

        [TestCase("", 18, 370, "Open Gnaw", "UseMystechDeviceOnEnemy, Oda, the Charm, Gnaw")]
        [TestCase("blocked", 18, 370, "Refused Gnaw", "NoLineOfSightTo, Oda, Gnaw")]
        [TestCase("", 51, 370, "Refused Nib", "NoLineOfSightTo, Oda, Nib")]
        [TestCase("", 230, 400, "Open kindly Vex", "UseMystechDeviceOnFriend, Oda, the Charm, Vex")]
        [TestCase("blocked", 230, 400, "Refused kindly Vex", "NoLineOfSightTo, Oda, Vex")]
        [TestCase("blocked", 20, 400, "Open kindly Oda", "UseMystechDeviceOnFriend, Oda, the Charm, Oda")]
        [TestCase("dead", 230, 400, "Refused kindly Vex", "NoLineOfSightTo, Oda, Vex")]
        public void MystechGoesByWhatIsClear(string way, int x, int y, string aim, string help)
        {
            stage.Begin();
            SetWay(way);
            if (way == "dead")
            {
                stage.Vex.Member.Health = 0f;
            }

            stage.Order(4);
            stage.ClickRow(1, 1);
            stage.Point(x, y);
            Assert.That(stage.Aim, Is.EqualTo(aim));
            Assert.That(stage.Choice.Help, Is.EqualTo(help));
        }

        [Test]
        public void HimselfNeedsNoClearLine()
        {
            stage.Ground.Blocked.Add("1-1");
            stage.Order(4);
            stage.ClickRow(1, 1);
            stage.Point(20, 400);
            Assert.That(stage.Aim, Is.EqualTo("Open kindly Oda"));
        }

        [Test]
        public void AnAimStaysAsItWasJudgedUntilHeDies()
        {
            stage.Order(1);
            stage.Point(18, 370);
            stage.Ground.Far.Add("1-4");
            stage.Frame();
            Assert.That(stage.Aim, Is.EqualTo("Open Gnaw"));
            Assert.That(stage.Mark, Is.EqualTo("icon 0, no face"));
            stage.Gnaw.Member.Health = 0f;
            stage.Frame();
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Choice.Help, Is.EqualTo("AttackWith, Oda, Gnaw, Stick"));
        }

        [TestCase(true, "TooFar Gnaw", "TooFar", "TooFar Rax")]
        [TestCase(false, "Nowhere", "Nowhere", "Nowhere")]
        public void ARefusedAimStaysAtThePlace(bool isRefused, string dying, string gone, string next)
        {
            SetWay(isRefused ? "far" : string.Empty);
            stage.Order(1);
            stage.Point(18, 370);
            stage.PointAway();
            stage.Gnaw.Member.Health = 0f;
            stage.Frame();
            Assert.That(stage.Aim, Is.EqualTo(dying));
            stage.Battle.Fighters.Remove(stage.Gnaw);
            stage.Frame();
            Assert.That(stage.Aim, Is.EqualTo(gone));
            stage.Enemy("Rax", 10);
            stage.Frame();
            Assert.That(stage.Aim, Is.EqualTo(next));
        }

        [Test]
        public void AnOpenAimGoesOverToWhoGetsThePlaceAtOnce()
        {
            stage.Order(1);
            stage.Point(18, 370);
            stage.PointAway();
            stage.Battle.Fighters.Remove(stage.Gnaw);
            stage.Enemy("Rax", 10);
            stage.Frame();
            Assert.That(stage.Aim, Is.EqualTo("Open Rax"));
        }

        [Test]
        public void SomebodyDyingIsOnlyLookedAt()
        {
            stage.Gnaw.Member.Health = 0f;
            stage.Order(1);
            stage.Point(18, 370);
            Assert.That(stage.Aim, Is.EqualTo("Nowhere"));
            Assert.That(stage.Choice.Help, Is.EqualTo("UndefinedHotButton"));
            Assert.That(stage.Viewed, Is.EqualTo("from 1, at 4"));
        }

        // The command, and a click on the row of the thing or the skill.
        private void Take(string what)
        {
            stage.Data.Add("Rest", "effect=calm:1 use_target=self bouge_cost=0");
            stage.Oda.Member.Skills.Add("Rest");
            stage.Oda.Member.Bouge = 60f;
            stage.Data.Add("Quake", "type=item effect=hurt:9;radial:2000 use_target=monster");
            stage.Things.Add(new Stories.Thing("Quake"));
            stage.Begin();
            string[] things = { "Salve", "Bomb", "Quake" };
            int row = System.Array.IndexOf(things, what) + 1;
            bool isThing = row > 0;
            stage.Order(isThing ? 3 : 5);
            stage.ClickRow(
                isThing ? row : stage.Oda.Member.Skills.IndexOf(what) + 1,
                isThing ? things.Length : 4);
        }

        private void SetWay(string way)
        {
            if (way.Contains("blocked"))
            {
                stage.Ground.Blocked.UnionWith(new[] { "1-4", "1-2" });
            }

            if (way.Contains("far"))
            {
                stage.Ground.Far.UnionWith(new[] { "1-4", "1-2" });
            }
        }
    }
}
