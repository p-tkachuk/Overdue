using System.Linq;
using NUnit.Framework;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What the pages behind a battle tell, and how they are turned.</summary>
    public class ResultPageTests
    {
        private ResultStage stage;

        [SetUp]
        public void Prepare() => stage = new ResultStage();

        // Vex is at 1560 then, Oda at 960 and Tam at 3010. With 100 Oda is at 1000, which is just the next level.
        [TestCase(60, "ExperienceEarned; GainsXp Vex 60; GainsXp Oda 60; GainsXpLevelUp Tam 60", 1)]
        [TestCase(100, "ExperienceEarned; GainsXp Vex 100; GainsXpLevelUp Oda 100; GainsXpLevelUp Tam 100", 2)]
        [TestCase(0, "ExperienceEarned; GainsXp Vex 0; GainsXp Oda 0; GainsXp Tam 0", 0)]
        public void TheFirstPageSaysWhatEachHasGained(int experience, string page, int rises)
        {
            stage.Open(experience);
            Assert.That(stage.Page(), Is.EqualTo(page));
            Assert.That(stage.Heard.Count, Is.EqualTo(rises));
        }

        [Test]
        public void ANewLevelIsHeardEverywhere()
        {
            stage.Open(60);
            stage.Page();
            SoundCue cue = stage.Heard.Single();
            Assert.That(cue.Name, Is.EqualTo("player/level_up.wav"));
            Assert.That(cue.Volume, Is.EqualTo(1f));
            Assert.That(cue.Source, Is.Null);
            Assert.That(cue.Place, Is.Null);
            Assert.That(cue.Channel, Is.EqualTo(0));
            Assert.That(cue.IsLooped, Is.False);
        }

        [Test]
        public void ANewLevelIsToldWithThatAndNothingElseIsChanged()
        {
            stage.Party.Find("Tam").ToldLevel = 7;
            stage.Open(1100);
            Assert.That(stage.Party.Members.Select(one => one.ToldLevel), Is.EqualTo(new[] { 3, 3, 7 }));
            Assert.That(stage.Party.Members.Select(one => one.Level), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(stage.Party.Members.Select(one => one.Experience), Is.EqualTo(new[] { 900, 1500, 2950 }));
        }

        [Test]
        public void ItTellsWhatWasThereAsItOpened()
        {
            stage.Drop(0, "Rope");
            stage.Open(60);
            foreach (Overdue.Stories.Member one in stage.Party.Members)
            {
                one.Experience += 60;
                one.Level = stage.LevelAt(one.Experience);
            }

            stage.Party.Members.RemoveAt(0);
            Assert.That(
                stage.Page(), Is.EqualTo("ExperienceEarned; GainsXp Vex 60; GainsXp Oda 60; GainsXpLevelUp Tam 60"));
            string figures = string.Join("; ", stage.Paint());
            Assert.That(figures, Does.Contain("\"BootyXp 1560\""));
            Assert.That(figures, Does.Not.Contain("\"BootyXp 1620\""));
        }

        [Test]
        public void ThingsOfANameAreAddedTogether()
        {
            stage.Drop(0, "Rope", "2 Lamp");
            stage.Drop(0, "rope", "Nail");
            stage.Drop(0, "3 Rope", "Lamp");
            stage.Open();
            stage.Results.Press(ResultStage.CLICK);
            Assert.That(stage.Page(), Is.EqualTo("ItemsFound; 4 Rope; 3 Lamp; 1 rope; 1 Nail"));
        }

        [Test]
        public void FiveThingsAreOnAPageAndTheMoneyIsOnEach()
        {
            stage.Drop(70, "A", "B", "C");
            stage.Drop(5, "D", "E", "F", "G");
            stage.Open();
            stage.Results.Press(ResultStage.CLICK);
            Assert.That(stage.Page(), Is.EqualTo("ItemsFound; Bucks 75; 1 A; 1 B; 1 C; 1 D; 1 E"));
            stage.Results.Press(ResultStage.CLICK);
            Assert.That(stage.Page(), Is.EqualTo("ItemsFound; Bucks 75; 1 F; 1 G"));
            stage.Results.Press(ResultStage.CLICK);
            Assert.That(stage.Results.IsOpen, Is.False);
            Assert.That(stage.Ends, Is.EqualTo(1));
        }

        [TestCase(5, 1)]
        [TestCase(10, 2)]
        public void BehindAFullLastPageComesAnEmptyOne(int things, int pages)
        {
            stage.Drop(3, Enumerable.Range(0, things).Select(at => "Thing" + at).ToArray());
            stage.Open();
            for (int page = 0; page < pages; page++)
            {
                stage.Results.Press(ResultStage.CLICK);
                Assert.That(stage.Page(), Does.StartWith("ItemsFound; Bucks 3; 1 Thing" + 5 * page));
            }

            stage.Results.Press(ResultStage.CLICK);
            Assert.That(stage.Results.IsOpen, Is.True);
            Assert.That(stage.Page(), Is.Empty);
            stage.Results.Press(ResultStage.CLICK);
            Assert.That(stage.Results.IsOpen, Is.False);
        }

        [Test]
        public void MoneyWithoutThingsIsNotTold()
        {
            stage.Drop(300);
            stage.Open();
            Assert.That(stage.Page(), Does.Not.Contain("Bucks"));
            Assert.That(stage.Results.Press(ResultStage.CLICK), Is.True);
            Assert.That(stage.Results.IsOpen, Is.False);
            Assert.That(stage.Ends, Is.EqualTo(1));
        }

        [Test]
        public void OnlyTheClickTurnsThePage()
        {
            stage.Drop(0, "Rope");
            Assert.That(stage.Results.IsOpen, Is.False);
            Assert.That(stage.Results.Press(ResultStage.CLICK), Is.False);
            stage.Open();
            Assert.That(stage.Results.IsOpen, Is.True);
            foreach (string key in new[] { "ENTER", "SPACE", "ESCAPE", "MOUSE2", "1" })
            {
                Assert.That(stage.Results.Press(key), Is.False, key);
            }

            Assert.That(stage.Page(), Does.StartWith("ExperienceEarned"));
            Assert.That(stage.Results.Press(ResultStage.CLICK), Is.True);
            Assert.That(stage.Page(), Is.EqualTo("ItemsFound; 1 Rope"));
            Assert.That(stage.Ends, Is.EqualTo(0));
            stage.Results.Press(ResultStage.CLICK);
            Assert.That(stage.Results.Press(ResultStage.CLICK), Is.False);
            Assert.That(stage.Ends, Is.EqualTo(1));
        }

        [Test]
        public void TheNextOnesCanBeOpenedFromTheEnd()
        {
            bool wasOpen = true;
            stage.Open(() =>
            {
                wasOpen = stage.Results.IsOpen;
                stage.Open(60);
            });
            Assert.That(stage.Results.Press(ResultStage.CLICK), Is.True);
            Assert.That(wasOpen, Is.False);
            Assert.That(stage.Results.IsOpen, Is.True);
            Assert.That(stage.Page(), Does.Contain("GainsXp Vex 60"));
            stage.Results.Press(ResultStage.CLICK);
            Assert.That(stage.Results.IsOpen, Is.False);
            Assert.That(stage.Ends, Is.EqualTo(1));
        }

        [Test]
        public void ClosedEarlyNothingFollows()
        {
            stage.Results.Close();
            stage.Drop(0, "Rope");
            stage.Open();
            stage.Results.Press(ResultStage.CLICK);
            stage.Results.Close();
            Assert.That(stage.Results.IsOpen, Is.False);
            Assert.That(stage.Paint(), Is.Empty);
            Assert.That(stage.Results.Press(ResultStage.CLICK), Is.False);
            stage.Results.Close();
            Assert.That(stage.Ends, Is.EqualTo(0));

            stage.Open(60);
            Assert.That(stage.Page(), Does.StartWith("ExperienceEarned; GainsXp Vex 60"));
        }

        [Test]
        public void OpenedAnewTheyBeginAnew()
        {
            int before = 0;
            stage.Drop(0, "Rope");
            stage.Open(() => before++);
            stage.Results.Press(ResultStage.CLICK);
            stage.Drop(0, "Nail");
            stage.Open(60);
            Assert.That(stage.Page(), Does.StartWith("ExperienceEarned; GainsXp Vex 60"));
            stage.Results.Press(ResultStage.CLICK);
            Assert.That(stage.Page(), Is.EqualTo("ItemsFound; 1 Rope; 1 Nail"));
            stage.Results.Press(ResultStage.CLICK);
            Assert.That(stage.Ends, Is.EqualTo(1));
            Assert.That(before, Is.EqualTo(0));
        }
    }
}
