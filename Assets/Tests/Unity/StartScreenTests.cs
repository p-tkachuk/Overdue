using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.App;
using Overdue.Files;
using Overdue.Settings;
using Overdue.Tools.StartMenu;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Overdue.Tests
{
    /// <summary>The start menu, built with a made-up game.</summary>
    public sealed class StartScreenTests
    {
        private const string ALL = "Enable all";

        private GameObject parent;
        private string folder;
        private GameFolder gameFolder;

        [SetUp]
        public void Prepare()
        {
            parent = new GameObject("StartScreenTests");
            folder = Path.Combine(Path.GetTempPath(), "overdue-start-" + Guid.NewGuid().ToString("N"));
            string install = MadeUpInstall.Create(folder);
            gameFolder = FolderWith(string.Empty, install);
        }

        [TearDown]
        public void CleanUp()
        {
            Object.DestroyImmediate(parent);
            Directory.Delete(folder, true);
        }

        [Test]
        public void TheGameCanBeStartedOnlyFromAFolderThatWasChecked()
        {
            StartScreen.Create(parent.transform, gameFolder, new Choices(), () => { }, () => { });
            InputField field = parent.GetComponentInChildren<InputField>();
            Button start = Find("Start Game");
            Assert.That(field.text, Is.EqualTo(gameFolder.Data));
            Assert.That(start.interactable, Is.True);

            field.text = folder;
            Assert.That(start.interactable, Is.False);
            Find("Check").onClick.Invoke();
            Assert.That(start.interactable, Is.False);

            field.text = Path.Combine(folder, "install");
            Find("Check").onClick.Invoke();
            Assert.That(start.interactable, Is.True);
            Assert.That(field.text, Is.EqualTo(gameFolder.Data));
        }

        [Test]
        public void AnotherVersionOfTheGameIsToldAndCanBeStarted()
        {
            GameFolder other = FolderWith(
                "program one ../one.dll " + new string('0', 64), Path.Combine(folder, "install"));
            StartScreen.Create(parent.transform, other, new Choices(), () => { }, () => { });

            Assert.That(parent.GetComponentsInChildren<Text>().Select(text => text.text),
                Has.Some.Contains("one.dll is of another version"));
            Assert.That(Find("Start Game").interactable, Is.True);
        }

        [Test]
        public void TheVersionOfTheProgramIsTold()
        {
            StartScreen.Create(parent.transform, gameFolder, new Choices(), () => { }, () => { });

            Assert.That(Texts(), Has.Some.EndsWith("Version " + Application.version));
        }

        [Test]
        public void ThereIsNoStartAsLongAsThereIsNothingToStart()
        {
            StartScreen.Create(parent.transform, gameFolder, new Choices(), () => { }, null);

            Assert.That(Find("Start Game").interactable, Is.False);
        }

        [Test]
        public void ASwitchChangesItsChoiceAndHasItKept()
        {
            var choices = new Choices();
            string[] before = On(choices);
            int kept = 0;
            StartScreen.Create(parent.transform, gameFolder, choices, () => kept++, null);
            Toggle[] switches = Switches().Where(one => one.name != ALL).ToArray();

            foreach (Toggle one in switches)
            {
                string[] on = On(choices);
                one.isOn = !one.isOn;
                Assert.That(on.Except(On(choices)).Concat(On(choices).Except(on)).Count(), Is.EqualTo(1), one.name);
            }

            Assert.That(On(choices), Is.EquivalentTo(
                typeof(Choices).GetProperties().Select(one => one.Name).Except(before)));
            Assert.That(kept, Is.EqualTo(switches.Length));
        }

        [Test]
        public void ThereIsASwitchForEveryChoiceAndOneForAllFixes()
        {
            StartScreen.Create(parent.transform, gameFolder, new Choices(), () => { }, null);

            Assert.That(Switches(), Has.Length.EqualTo(typeof(Choices).GetProperties().Length + 1));
            Assert.That(Switches().Select(one => one.name), Is.Unique);
        }

        [Test]
        public void AllFixesAreTurnedAtOnceAndNothingElse()
        {
            var choices = new Choices();
            int kept = 0;
            StartScreen.Create(parent.transform, gameFolder, choices, () => kept++, null);

            Switch(ALL).isOn = true;
            Assert.That(typeof(Choices).GetProperties().Select(one => one.Name).Except(On(choices)),
                Is.EquivalentTo(new[] { nameof(Choices.CanSkipScenes), nameof(Choices.HasSmoothPictures) }));
            Assert.That(kept, Is.EqualTo(1));

            Switch(ALL).isOn = false;
            Assert.That(On(choices), Is.EqualTo(new[] { nameof(Choices.WaitsForScreen) }));
            Assert.That(Switches().Count(one => one.isOn), Is.EqualTo(1));
        }

        [Test]
        public void TheSwitchForAllIsOnOnlyWhileAllAre()
        {
            StartScreen.Create(parent.transform, gameFolder, new Choices(), () => { }, null);
            string[] basics = { ALL, "Skippable cinematics", "Improved graphics", "V-sync" };
            Toggle[] fixes = Switches().Where(one => !basics.Contains(one.name)).ToArray();

            foreach (Toggle one in fixes)
            {
                Assert.That(Switch(ALL).isOn, Is.False);
                one.isOn = true;
            }

            Assert.That(Switch(ALL).isOn, Is.True);
            fixes[0].isOn = false;
            Assert.That(Switch(ALL).isOn, Is.False);
            Assert.That(fixes.Count(one => one.isOn), Is.EqualTo(fixes.Length - 1));
        }

        [Test]
        public void TheFixesHaveAPageOfTheirOwn()
        {
            StartScreen.Create(parent.transform, gameFolder, new Choices { MendsTowerDoor = true }, () => { }, null);
            Assert.That(IsSeen("Tower door"), Is.False);
            Assert.That(IsSeen("V-sync"), Is.True);
            Assert.That(Texts(), Has.Some.StartsWith("1 of "));

            Find("Fixes").onClick.Invoke();
            Assert.That(IsSeen("Tower door"), Is.True);
            Assert.That(IsSeen("V-sync"), Is.False);

            Switch("Blocked ways").isOn = true;
            Find("Back").onClick.Invoke();
            Assert.That(IsSeen("Tower door"), Is.False);
            Assert.That(IsSeen("V-sync"), Is.True);
            Assert.That(Texts(), Has.Some.StartsWith("2 of "));
        }

        [Test]
        public void TheGameIsAllThatCanBeStartedFromIt()
        {
            StartScreen.Create(parent.transform, gameFolder, new Choices(), () => { }, () => { });

            Assert.That(parent.GetComponentsInChildren<Button>(true).Select(one => one.name),
                Is.SubsetOf(new[] { "Browse...", "Check", "Quit", "Start Game", "Fixes", "Back" }));
        }

        [Test]
        public void TheArrowsGoAcrossFromASwitchToTheOneBesideIt()
        {
            StartScreen.Create(parent.transform, gameFolder, new Choices(), () => { }, null);

            Assert.That(Switch("Improved graphics").navigation.selectOnRight, Is.SameAs(Find("Fixes")));
            Assert.That(Find("Fixes").navigation.selectOnLeft, Is.SameAs(Switch("Improved graphics")));
            Assert.That(
                Switch("Tower door").navigation.selectOnRight, Is.SameAs(Switch("Missing floors and walls")));
            Assert.That(Switch("Missing floors and walls").navigation.selectOnLeft, Is.SameAs(Switch("Tower door")));
            Assert.That(Switch(ALL).navigation.selectOnDown, Is.SameAs(Switch("Blocked ways")));
        }

        private static string[] On(Choices choices) => typeof(Choices).GetProperties()
            .Where(one => (bool)one.GetValue(choices)).Select(one => one.Name).ToArray();

        // Those of the page that is not shown too.
        private Toggle[] Switches() => parent.GetComponentsInChildren<Toggle>(true);

        private Toggle Switch(string name) => Switches().Single(one => one.name == name);

        private bool IsSeen(string name) => Switch(name).gameObject.activeInHierarchy;

        private IEnumerable<string> Texts() => parent.GetComponentsInChildren<Text>().Select(one => one.text);

        private GameFolder FolderWith(string textPlaces, string install) => new GameFolder(
            Path.Combine(folder, "game-folder.txt"), textPlaces, new[] { GameInstall.COMMAND_LINE_SWITCH, install });

        private Button Find(string name) => parent.GetComponentsInChildren<Button>(true).Single(one => one.name == name);
    }
}
