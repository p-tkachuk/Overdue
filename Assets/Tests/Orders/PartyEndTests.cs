using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>A story out of a save without a level, whose party can be split.</summary>
    public sealed class PartyEndTests
    {
        private static readonly Vector3 SOMEWHERE = new Vector3(1f, 2f, 3f);

        private PartyStage stage;

        [SetUp]
        public void Begin() => stage = new PartyStage("Boots", "Paco").Enter();

        [Test]
        public void TheFirstPartyIsPlayedAgainWithItsLeader()
        {
            stage.Say("set_party_leader paco", "create_party 1 rho", "operate_on_party 1");
            Assert.That(stage.InTheParty, Is.EqualTo("Rho*"));
            stage.Story.Variables.Set("rho_in_party", 1);
            stage.Party.Find("Boots").Place = SOMEWHERE;

            new PartyStage().EndSplitOf(stage);

            Assert.That(stage.Party.Number, Is.Zero);
            Assert.That(stage.Party.Waiting, Is.Empty);
            Assert.That(stage.InTheParty, Is.EqualTo("Boots Paco*"));
            Assert.That(stage.Party.Others.Select(one => one.Name), Is.EqualTo(new[] { "Rho" }));
            Assert.That(stage.InNumbers(), Is.Empty);
            Assert.That(stage.Party.Find("Boots").Place, Is.EqualTo(SOMEWHERE));
        }

        [Test]
        public void WhoeverWaitsIsForgottenWhereTheFirstIsPlayed()
        {
            stage.Say("create_party 1 rho", "create_party 2 pal");
            stage.Story.Variables.Set("boots_in_party", 1);

            new PartyStage().EndSplitOf(stage);

            Assert.That(stage.Party.Waiting, Is.Empty);
            Assert.That(stage.InTheParty, Is.EqualTo("Boots* Paco"));
            Assert.That(stage.Party.Others.Select(one => one.Name), Is.EquivalentTo(new[] { "Rho", "PAL" }));
            Assert.That(stage.InNumbers(), Is.EqualTo("boots"));
        }

        [Test]
        public void APartyThatIsNotSplitStaysAsItIs()
        {
            stage.Say("set_party_leader paco");
            string numbers = stage.InNumbers();
            Assert.That(numbers, Is.EqualTo("boots paco"));

            new PartyStage().EndSplitOf(stage);

            Assert.That(stage.InTheParty, Is.EqualTo("Boots Paco*"));
            Assert.That(stage.InNumbers(), Is.EqualTo(numbers));
        }
    }
}
