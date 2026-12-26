using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Skills, and battles that were fought: sections 7 and 8.</summary>
    public sealed class RecordSkillTests
    {
        [TestCase("add_battle_skill Iron Broom", "learn Iron")]
        [TestCase("add_battle_skill \"Iron Broom\"", "learn Iron Broom")]
        [TestCase("remove_battle_skill hop", "forget hop")]
        public void AsksTheRulesOfSkills(string line, string asked)
        {
            var stage = new RecordStage();
            stage.Say(line);
            Assert.That(stage.TakeSaid(), Is.EqualTo(asked));
        }

        [Test]
        public void TellsWhetherAnybodyHasASkill()
        {
            var stage = new RecordStage();
            stage.Cy.Skills.Add("Hop");
            stage.Dee.Skills.Add("Skip");
            Assert.That(stage.Ask("is_skill_acquired hop v"), Is.EqualTo(1));
            Assert.That(stage.Ask("is_skill_acquired skip v"), Is.EqualTo(1), "of one who is not in the party");
            Assert.That(stage.Ask("is_skill_acquired jump v"), Is.EqualTo(0));
        }

        [Test]
        public void GoesByTheFirstMemberWithAWorldSkill()
        {
            var stage = new RecordStage();
            stage.Dee.WorldSkills.Add(new WorldSkill("Climb", 9f));
            Assert.That(stage.Ask("get_world_skill_level climb v"), Is.EqualTo(-1));
            stage.Say("set_world_skill_level climb 3");
            Assert.That(stage.Dee.WorldSkill("climb").Level, Is.EqualTo(9f));

            stage.Bo.WorldSkills.Add(new WorldSkill("Climb", 2.7f));
            stage.Cy.WorldSkills.Add(new WorldSkill("Climb", 5f));
            Assert.That(stage.Ask("get_world_skill_level climb v"), Is.EqualTo(2));
            stage.Say("set_world_skill_level climb 3.5");
            Assert.That((stage.Bo.WorldSkill("climb").Level, stage.Cy.WorldSkill("climb").Level),
                Is.EqualTo((4f, 5f)));
        }

        [TestCase("mill", "Yard, Mill2")]
        [TestCase("lake", "Mill, Yard, Mill, Mill2")]
        [TestCase("*", "")]
        public void ForgetsBattles(string name, string left)
        {
            foreach (bool isOnConsole in new[] { false, true })
            {
                var stage = new RecordStage();
                foreach (string battle in new[] { "Mill", "Yard", "Mill", "Mill2" })
                {
                    stage.Story.Fought.Add(new FoughtBattle(battle, isRepeated: battle == "Yard"));
                }

                if (isOnConsole)
                {
                    stage.Tell("resetbattle " + name);
                }
                else
                {
                    stage.Say("resetbattle " + name);
                }

                Assert.That(string.Join(", ", stage.Story.Fought.Select(battle => battle.Name)), Is.EqualTo(left));
                Assert.That(stage.Ask("have_fought_battle yard v"), Is.EqualTo(left.Contains("Yard") ? 1 : 0));
            }
        }

        // "Mill" and "Yard" have been fought, and their people are gone from two maps. The rest only looks like that.
        [TestCase("mill", "8 battlegroupname Yard; "
            + "7 battlegroupname Mill2; 7 battlegroupname Lake; 7 targetname Mill; 7  ")]
        [TestCase("lake", "7 battlegroupname Mill; 8 battlegroupname Mill; 8 battlegroupname Yard; "
            + "7 battlegroupname Mill2; 7 battlegroupname Lake; 7 targetname Mill; 7  ")]
        [TestCase("*", "7 battlegroupname Mill2; 7 battlegroupname Lake; 7 targetname Mill; 7  ")]
        public void BringsBackThePeopleOfAForgottenBattle(string name, string left)
        {
            foreach (bool isOnConsole in new[] { false, true })
            {
                var stage = new RecordStage();
                stage.Story.Fought.Add(new FoughtBattle("Mill", isRepeated: false));
                stage.Story.Fought.Add(new FoughtBattle("Yard", isRepeated: false));
                foreach ((uint map, string key, string value) in new[]
                {
                    (7u, "battlegroupname", "Mill"), (8u, "battlegroupname", "Mill"), (8u, "battlegroupname", "Yard"),
                    (7u, "battlegroupname", "Mill2"), (7u, "battlegroupname", "Lake"), (7u, "targetname", "Mill"),
                })
                {
                    stage.Story.Gone.All.Add(new GoneThings(map, key, value));
                }

                stage.Story.Gone.All.Add(new GoneThings(7, new Vector3(1f, 2f, 3f)));
                if (isOnConsole)
                {
                    stage.Tell("resetbattle " + name);
                }
                else
                {
                    stage.Say("resetbattle " + name);
                }

                Assert.That(
                    string.Join("; ", stage.Story.Gone.All.Select(gone => $"{gone.Map} {gone.Key} {gone.Value}")),
                    Is.EqualTo(left));
            }
        }
    }
}
