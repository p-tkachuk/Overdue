using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The seven numbers that say who is in the party.</summary>
    public sealed class PartyNumberTests
    {
        private PartyStage stage;

        [SetUp]
        public void Begin()
        {
            stage = new PartyStage("Boots", "Rho", "PAL").Enter();
            stage.Say("set_party_leader rho");
        }

        [Test]
        public void SevenNumbersSayWhoIsInIt()
        {
            Assert.That(stage.InNumbers(), Is.EqualTo("boots pal rho"));

            stage.Say("remove_npc_from_party pal");
            Assert.That(stage.InNumbers(), Is.EqualTo("boots rho"));

            stage.Say("add_npc_to_party paco");
            Assert.That(stage.InNumbers(), Is.EqualTo("boots paco rho"));
        }

        [Test]
        public void WhatADialogWritesThereStaysUntilThePartyChanges()
        {
            Variables variables = stage.Story.Variables;
            variables.Set("PACO_in_party", 1.0);
            variables.Set("boots_in_party", 0.0);

            stage.Say("add_npc_to_party paco", "add_npc_to_party boots", "set_party_leader rho");
            stage.Tick();
            stage.Frame();
            Assert.That(stage.InNumbers(), Is.EqualTo("paco pal rho"));

            stage.Say("set_party_leader boots");
            Assert.That(stage.InNumbers(), Is.EqualTo("boots pal rho"));
        }

        [TestCase("create_party 1 paco")]
        [TestCase("set_party_members 1 paco")]
        public void AfterGoingOverNoneSaysAnything(string line)
        {
            stage.Say(line);
            Assert.That(stage.InNumbers(), Is.Empty);

            stage.Say("set_party_leader boots");
            Assert.That(stage.InNumbers(), Is.EqualTo("boots pal rho"));

            stage.Say("operate_on_party 1");
            Assert.That(stage.InNumbers(), Is.Empty);

            stage.Say("add_npc_to_party stiletto");
            Assert.That(stage.InNumbers(), Is.EqualTo("paco stiletto"));
        }
    }
}
