using System.Linq;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Stories;
using Overdue.Tools.DebugMenu;

namespace Overdue.Tests
{
    /// <summary>The debug menu and the game: over what it opens, and that a save has its changes.</summary>
    public sealed class DebugMenuGameTests
    {
        private DebugMenuStage stage;

        [SetUp]
        public void Prepare() => stage = new DebugMenuStage();

        [TearDown]
        public void CleanUp() => stage.Dispose();

        [Test]
        public void ItOpensOverAllButAMenuAndKnowsWhatGoesOn()
        {
            Assert.That(DebugMenuOpener.CanOpen(null), Is.False);
            Assert.That(DebugMenuOpener.CanOpen(stage.Game), Is.True);
            Assert.That(DebugMenuOpener.StoryOf(stage.Game, stage.Parts).IsWalking, Is.True);

            stage.Game.Holds.Take(Holder.Battle, Things.Keys);
            PlayedStory inBattle = DebugMenuOpener.StoryOf(stage.Game, stage.Parts);
            Assert.That(DebugMenuOpener.CanOpen(stage.Game), Is.True);
            Assert.That((inBattle.IsInBattle, inBattle.IsWalking), Is.EqualTo((true, false)));
            stage.Game.Holds.LetGo(Holder.Battle, Things.Keys);

            stage.Game.Holds.Take(Holder.Photographing, Things.Keys);
            PlayedStory withCamera = DebugMenuOpener.StoryOf(stage.Game, stage.Parts);
            Assert.That((withCamera.IsInBattle, withCamera.IsWalking), Is.EqualTo((false, false)));
            stage.Game.Holds.LetGo(Holder.Photographing, Things.Keys);

            stage.Game.Holds.Take(Holder.Scene, Things.Leader);
            PlayedStory inScene = DebugMenuOpener.StoryOf(stage.Game, stage.Parts);
            Assert.That((inScene.IsInBattle, inScene.IsWalking), Is.EqualTo((false, false)));
            Assert.That(inScene.People.Leave("Paco"), Is.Not.Null);
            Assert.That(stage.Party.Members.Count, Is.EqualTo(2));

            stage.Game.Holds.Take(Holder.Menu, Things.Keys);
            Assert.That(DebugMenuOpener.CanOpen(stage.Game), Is.False);
        }

        [Test]
        public void ASaveHasTheChanges()
        {
            stage.Open("Characters");
            stage.Drag("The level.", 19f);
            stage.Click("Known or not.");
            stage.Click("Click to go from no skill");
            stage.Type("A bonus to the mystic", "3");
            stage.Click("Click to choose what goes here", 2);
            stage.Click("Click to put it on. Big Cell");
            stage.Type("The NRG", "150");
            stage.Click("This page. Its key is 2");
            stage.Type("The party's money.", "777");
            stage.Click("Click to give one. Tin Key");
            stage.Click("This page. Its key is 3");
            stage.Type("The petals", "4");
            stage.Click("Gives the party a new device.");
            stage.Click("Click to give the party one. Crate");
            stage.Click("Adds one with the nodes");
            stage.Click("MossBug");
            stage.Click("A slot.");
            stage.Screen.Close();
            Member before = stage.Rho;

            stage.SaveAndGoOn();

            Member rho = stage.Rho;
            Party party = stage.Party;
            Assert.That(rho, Is.Not.SameAs(before));
            Assert.That((rho.Level, rho.Experience, rho.MindBonus, rho.Nrg), Is.EqualTo(
                (20, stage.Parts.Party.Members.ExperienceAt(20), 3, 150f)));
            Assert.That((rho.Worn.Single().Name, rho.Skills.Single(), rho.WorldSkills.Single().Name),
                Is.EqualTo(("Big Cell", "Whistle", "picklock")));
            Assert.That((party.Money, party.Count("Tin Key"), party.Count(BugBox.PETAL)), Is.EqualTo((777, 1, 4)));
            BoxedBug moss = stage.Game.Story.Bugs.Of(0).Single();
            Assert.That(stage.Parts.Magic.Devices.HolderOf(party, moss), Is.SameAs(party.Carried("Crate")));
            Assert.That(stage.Game.Story.Bugs.Petals, Is.EqualTo(4));
        }
    }
}
