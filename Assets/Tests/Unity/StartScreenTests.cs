using System;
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
        public void ThereIsNoStartAsLongAsThereIsNothingToStart()
        {
            StartScreen.Create(parent.transform, gameFolder, new Choices(), () => { }, null);

            Assert.That(Find("Start Game").interactable, Is.False);
        }

        [Test]
        public void ASwitchChangesItsChoiceAndHasItKept()
        {
            var choices = new Choices();
            int kept = 0;
            StartScreen.Create(parent.transform, gameFolder, choices, () => kept++, null);
            Toggle[] switches = parent.GetComponentsInChildren<Toggle>();

            Array.ForEach(switches, one => one.isOn = !one.isOn);

            Assert.That(
                (choices.HasSmoothPictures, choices.HasMovingBillboards, choices.MendsStuckDoor, choices.WaitsForScreen,
                    kept),
                Is.EqualTo((true, true, true, false, 4)));
        }

        private GameFolder FolderWith(string textPlaces, string install) => new GameFolder(
            Path.Combine(folder, "game-folder.txt"), textPlaces, new[] { GameInstall.COMMAND_LINE_SWITCH, install });

        private Button Find(string name) => parent.GetComponentsInChildren<Button>().Single(one => one.name == name);
    }
}
