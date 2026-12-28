using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;
using UnityEngine.UI;

namespace Overdue.Tests
{
    /// <summary>The pages of the debug menu, each opened over a made-up party and used with every kind of control.</summary>
    public sealed class DebugMenuPageTests
    {
        private DebugMenuStage stage;

        [SetUp]
        public void Prepare() => stage = new DebugMenuStage();

        [TearDown]
        public void CleanUp() => stage.Dispose();

        [Test]
        public void TheFiguresOfACharacterGoWhereTheyArePut()
        {
            Member rho = stage.Rho;
            stage.Open("Characters");

            stage.Drag("The level.", 11f);
            Assert.That((rho.Level, rho.ToldLevel), Is.EqualTo((12, 12)));
            stage.Hold("The level.", 1);
            Assert.That(rho.Level, Is.EqualTo(13));
            stage.Hold("The level.", 0);
            stage.Type("The slider goes as far", "+70");
            Assert.That(rho.Experience, Is.EqualTo(stage.Parts.Party.Members.ExperienceAt(12) + 70));
            stage.Type("The hit points", "33");
            Assert.That(rho.Health, Is.EqualTo(33f));
            stage.Type("A bonus to the figures", "5");
            stage.Type("A bonus to the mystic", "7");
            Assert.That((rho.BodyBonus, rho.MindBonus), Is.EqualTo((5, 7)));
            stage.Type("The hit points", "999999");
            Assert.That(rho.Health, Is.EqualTo((float)(int)rho.MostHealth));
            Assert.That(stage.Controls<Slider>("The NRG").Any(), Is.False, "They wear no cell.");
        }

        [Test]
        public void ACharacterWearsWhatIsPickedAndLearnsAndForgets()
        {
            Member rho = stage.Rho;
            stage.Open("Characters");

            Pick(0, "Iron Kettle");
            Pick(2, "Big Cell");
            Pick(3, "Block Ring");
            Pick(4, "Speed Ring");
            Pick(3, "Block Band");
            Assert.That(rho.Worn.Select(one => one.Name),
                Is.EqualTo(new[] { "Iron Kettle", "Big Cell", "Block Band", "Speed Ring" }));
            Assert.That(stage.Party.Things.Single().Name, Is.EqualTo("Block Ring"));
            stage.Click("Takes it off");
            Assert.That(rho.Worn.Count, Is.EqualTo(3));

            stage.Type("The NRG", "150");
            stage.Type("How many shields", "9");
            Assert.That((rho.Nrg, rho.Shields), Is.EqualTo((150f, 9)));
            rho.Health = 1f;
            stage.Click("Full hit points, NRG and shields.");
            Assert.That((rho.Health, rho.Nrg, rho.Shields), Is.EqualTo((rho.MostHealth, 400f, 20)));

            stage.Click("Known or not.", 1);
            Assert.That(rho.Skills, Is.EqualTo(new[] { "Loud Whistle" }));
            stage.Click("Teaches every battle skill.");
            stage.Click("Known or not.", 1);
            Assert.That(rho.Skills, Is.EqualTo(new[] { "Whistle" }));
            stage.Click("Click to go from no skill", 3);
            stage.Click("Click to go from no skill", 3);
            Assert.That((rho.WorldSkills.Single().Name, rho.WorldSkills.Single().Level), Is.EqualTo(("analyze", 2f)));
            stage.Click("Click to go from no skill", 3);
            Assert.That(rho.WorldSkills, Is.Empty);
        }

        [Test]
        public void WhoIsInThePartyAndLeadsChangesInTheLevelToo()
        {
            stage.Open("Characters");

            // The cards: Rho, Paco, and then the others.
            stage.Click("Makes this character the leader");
            Assert.That(stage.Party.Leader.Name, Is.EqualTo("Paco"));
            Assert.That(stage.Game.Level.Leader.Words["classname"], Is.EqualTo("character_paco").IgnoreCase);

            stage.Click("Click to see and change this character.", 3);
            Assert.That(stage.Party.Find("Fatima"), Is.Null);
            stage.Click("Puts this character in the party.");
            Assert.That(stage.Party.Members.Select(one => one.Name), Is.EqualTo(new[] { "Rho", "Paco", "Fatima" }));
            Assert.That(stage.Game.Level.Companions.Count(one => one != null), Is.EqualTo(2));

            stage.Click("In the party or not.", 0);
            Assert.That(stage.Party.Members.Select(one => one.Name), Is.EqualTo(new[] { "Paco", "Fatima" }));
            Assert.That(stage.Rho, Is.Not.Null, "The record stays.");
        }

        [Test]
        public void MoneyAndThingsComeAndGo()
        {
            Party party = stage.Party;
            stage.Open("Inventory");

            stage.Type("The party's money.", "500");
            stage.Type("The party's money.", "-50");
            stage.Click("Adds 1,000");
            Assert.That(party.Money, Is.EqualTo(1450));

            stage.Type("Shows only what has these words in its name or its text.", "tar");
            stage.Click("Click to give one. Ointment");
            stage.Click("Gives ten.");
            Assert.That(party.Count("Ointment"), Is.EqualTo(11));
            stage.Hold("One more.", 0);
            stage.Hold("One fewer.", 0);
            stage.Hold("One fewer.", 0);
            Assert.That(party.Count("Ointment"), Is.EqualTo(10));

            stage.Type("Shows only what has these words in its name or its text.", string.Empty);
            stage.Click("Shows only these.", 2);
            stage.Click("Click to give one. Lifeflower Petal");
            Assert.That(stage.Game.Story.Bugs.Petals, Is.EqualTo(1), "The box counts them too.");
            stage.Click("Takes it away, all of it.", 1);
            Assert.That(party.Things.Select(one => one.Name), Is.EqualTo(new[] { "Lifeflower Petal" }));
        }

        [Test]
        public void ADeviceIsAddedAndFilledWithBugs()
        {
            Story story = stage.Game.Story;
            stage.Open("MysTech");

            stage.Click("Gives the party a new device.");
            stage.Click("Click to give the party one. Crate");
            Thing crate = stage.Party.Things.Single();
            stage.Type("The petals", "12");
            Assert.That((stage.Party.Count(BugBox.PETAL), story.Bugs.Petals), Is.EqualTo((12, 12)));

            stage.Click("The green node. Click to give");
            stage.Click("Adds one with the nodes", 0);
            stage.Click("Adds one with the nodes", 1);
            BoxedBug moss = story.Bugs.Of(0).Single(), fern = story.Bugs.Of(1).Single();
            Assert.That(moss.Bug.Nodes, Is.EqualTo(Nodes.White | Nodes.Red | Nodes.Yellow | Nodes.Green));

            stage.Click("MossBug, 4 nodes: white, red, yellow, green. Click");
            stage.Click("A slot.");
            stage.Click("Closed.");
            stage.Click("FernBug, 4 nodes");
            stage.Click("The green node. A bug");
            Device inside = stage.Parts.Magic.Devices.Look(crate);
            Assert.That((inside.Slot(0, 0).Bug, inside.OnNode(3)), Is.EqualTo(((Bug?)moss.Bug, (Bug?)fern.Bug)));
            Assert.That((inside.State, inside.Slot(0, 1).IsOpen), Is.EqualTo((DeviceState.Ready, true)));

            // Without its green node the bug in the slot covers none any more for the other one.
            stage.Click("MossBug, 4 nodes");
            stage.Click("The green node. Click to give");
            Assert.That(stage.Parts.Magic.Devices.HolderOf(stage.Party, fern), Is.Null);
            stage.Click("Takes the bug out of the device that it sits in");
            Assert.That(story.Bugs.Of(0), Is.Empty);
            Assert.That(stage.Parts.Magic.Devices.Look(crate).State, Is.EqualTo(DeviceState.SlotsEmpty));
        }

        [Test]
        public void TheBoxIsFilledAndEmptiedAndADeviceGoesWithoutItsBugs()
        {
            Story story = stage.Game.Story;
            stage.Party.Things.Add(new Thing("Crate"));
            stage.Open("MysTech");

            stage.Click("Puts bugs with many nodes");
            Assert.That(Enumerable.Range(0, Bug.KINDS).Select(kind => story.Bugs.Of(kind).Count),
                Is.EqualTo(new[] { 8, 8, 8, 8, 8, 8, 8, 8, 0, 0, 0, 0, 0, 0, 0, 8 }));
            stage.Click("Opens all twelve slots.");
            stage.Click("MossBug, 7 nodes");
            stage.Click("A slot.", 11);
            stage.Click("Deletes every bug that sits in no device.");
            Assert.That(story.Bugs.Of(0).Single().Bug.Count, Is.EqualTo(7));

            stage.Click("Takes the device away");
            Assert.That(stage.Party.Things, Is.Empty);
            Assert.That((story.Bugs.Of(0).Count, story.Bugs.Of(0)[0].Device), Is.EqualTo((1, 0)));
        }

        [Test]
        public void InABattleOnlyWhatABattleCanTakeChanges()
        {
            Member rho = stage.Rho;
            stage.Open("Characters", isInBattle: true);

            Assert.That(stage.Controls<Slider>("The level.").Any(), Is.False);
            stage.Type("The hit points", "5");
            Assert.That(rho.Health, Is.EqualTo(5f));
            Assert.That(stage.Controls<Button>("Teaches every").Single().interactable, Is.False);
            Assert.That(stage.Controls<Button>("Makes this character").Single().interactable, Is.False);
            rho.Health = 0f;
            stage.Click("Full hit points, NRG and shields.");
            Assert.That(rho.Health, Is.Zero);

            stage.Click("This page. Its key is 3");
            Assert.That(stage.Says("MysTech cannot change in a battle."), Is.True);
        }

        // Opens the list of a place, looks for the thing, and clicks it.
        private void Pick(int place, string name)
        {
            stage.Click("Click to choose what goes here", place);
            stage.Type("Shows only what has these words.", name);
            stage.Click("Click to put it on. " + name);
        }
    }
}
