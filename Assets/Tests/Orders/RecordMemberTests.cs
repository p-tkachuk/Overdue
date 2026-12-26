using NUnit.Framework;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The party and its figures: section 6, and who is meant, section 2.</summary>
    public sealed class RecordMemberTests
    {
        [Test]
        public void TellsTheOrderOfJoining()
        {
            var stage = new RecordStage();
            Assert.That(stage.Ask("check_party_size v"), Is.EqualTo(3));
            Assert.That(stage.Ask("place_in_party ada v"), Is.EqualTo(1));
            Assert.That(stage.Ask("place_in_party cy v"), Is.EqualTo(3));
            Assert.That(stage.Ask("place_in_party dee v"), Is.EqualTo(0));
            stage.Say("get_party_order one$ two$ three$");
            Assert.That(
                (stage.Text("one$"), stage.Text("two$"), stage.Text("three$")), Is.EqualTo(("Ada", "Bo", "Cy")));
        }

        [Test]
        public void LeavesTheNamesOfThoseWhoAreNotThere()
        {
            var stage = new RecordStage();
            stage.Party.Members.RemoveAt(2);
            stage.SetText("three$", "before");
            stage.Say("get_party_order one$ two$ three$");
            Assert.That((stage.Text("two$"), stage.Text("three$")), Is.EqualTo(("Bo", "before")));
        }

        [TestCase("ada", 10.5)]
        [TestCase("which$", 20.0)]
        [TestCase("playerchar0", 20.0)]
        [TestCase("PlayerChar1", 10.5)]
        [TestCase("playerchar2", 30.0)]
        [TestCase("dee", 40.0)]
        [TestCase("eve", null)]
        [TestCase("playerchar3", null)]
        [TestCase("ada_handle", null)]
        public void FindsWhoIsMeant(string who, double? health)
        {
            var stage = new RecordStage();
            (stage.Ada.Health, stage.Bo.Health, stage.Cy.Health, stage.Dee.Health) = (10.5f, 20f, 30f, 40f);
            stage.SetText("which$", "bo");
            Assert.That(stage.Ask($"getplayercurrenthp {who} v"), Is.EqualTo(health));
        }

        [TestCase("ada", "Ada gets 5 NRG")]
        [TestCase("dee", "Dee gets 5 NRG")]
        [TestCase("ada_handle", "Ada gets 5 NRG")]
        [TestCase("bo_handle", "Bo gets 5 NRG")]
        [TestCase("dee_handle", "")]
        [TestCase("0", "")]
        [TestCase("999", "")]
        public void FindsSomebodyByAHandle(string who, string asked)
        {
            var stage = new RecordStage();
            stage.Say($"adjust_nrg {who} 5");
            Assert.That(stage.TakeSaid(), Is.EqualTo(asked));
            stage.Level = null;
            stage.Say("adjust_nrg ada_handle 5");
            Assert.That(stage.TakeSaid(), Is.Empty, "without a level");
        }

        [Test]
        public void SetsFiguresAsTheyAre()
        {
            var stage = new RecordStage();
            (stage.Ada.MostHealth, stage.Ada.MostNrg, stage.Ada.MostBouge) = (10f, 10f, 10f);
            stage.Say("setplayercurrenthp ada 50.5").Say("setplayercurrentnrg ada 60.5");
            stage.Say("setplayercurrentbouge ada -7.5");
            Assert.That((stage.Ada.Health, stage.Ada.Nrg, stage.Ada.Bouge), Is.EqualTo((50.5f, 60.5f, -7.5f)));
            Assert.That(stage.Ask("getplayercurrentbouge ada v"), Is.EqualTo(-7.5));
        }

        [TestCase("adjust_nrg ada -2.5", "Ada gets -2 NRG")]
        [TestCase("adjust_stat ada block=5", "block=5 works on Ada")]
        [TestCase("adjust_stat ada block 5", "block works on Ada")]
        [TestCase("adjust_stat bo_handle block", "block works on Bo")]
        [TestCase("add_xp dee 20.5", "Dee gains 21")]
        [TestCase("forceplayerlevel ada 1", "Ada gets level 1")]
        [TestCase("forceplayerlevel ada 98.5", "Ada gets level 99")]
        [TestCase("forceplayerlevel ada 0", "")]
        [TestCase("forceplayerlevel ada 100", "")]
        [TestCase("setpartylevel 5", "Ada gets level 5; Bo gets level 5; Cy gets level 5")]
        [TestCase("clamppartyleveltominimum 1", "all get at least level 1")]
        [TestCase("clamppartyleveltominimum 99.5", "all get at least level 99.5")]
        [TestCase("clamppartyleveltominimum 0.5", "")]
        [TestCase("clamppartyleveltominimum 100", "")]
        public void AsksTheRulesOfMembers(string line, string asked)
        {
            var stage = new RecordStage();
            stage.Say(line);
            Assert.That(stage.TakeSaid(), Is.EqualTo(asked));
        }

        [TestCase("check_stat ada block v", 6)]
        [TestCase("check_stat ada BLOCK v", 6)]
        [TestCase("check_stat ada speed v", -1)]
        [TestCase("check_stat ada luck v", 0)]
        [TestCase("check_stat bo block v", 0)]
        [TestCase("check_stat ada_handle block v", 6)]
        [TestCase("check_stat eve block v", 0)]
        public void SumsAnEffect(string line, int answer)
        {
            var stage = new RecordStage();
            stage.Things.On[stage.Ada] = new[]
            {
                new Effect("block", 2.9f), new Effect("speed", -1.7f), new Effect("block", 3.8f),
            };
            Assert.That(stage.Ask(line), Is.EqualTo(answer));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MindsTheShieldsOfOneCharacter(bool isMember)
        {
            var stage = new RecordStage();
            stage.Say("raiseshields").Say("removeshield");
            Assert.That(stage.TakeSaid(), Is.Empty, "without him");
            var boots = new Member("boots") { MostShields = 4 };
            (isMember ? stage.Party.Members : stage.Party.Others).Add(boots);
            stage.Say("raiseshields").Say("removeshield");
            Assert.That(stage.TakeSaid(), Is.EqualTo("boots has 4 shields up"), "without a cell");
            boots.Worn.Add(new Thing("hat"));
            boots.Worn.Add(new Thing("small cell"));
            stage.Say("removeshield");
            Assert.That(stage.TakeSaid(), Is.EqualTo("boots takes off small cell"));
        }
    }
}
