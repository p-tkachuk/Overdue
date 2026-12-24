using System;
using System.IO;
using NUnit.Framework;
using Overdue.App;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>What App keeps between runs. All of it goes into a folder made for the test.</summary>
    public sealed class ChoicesFileTests
    {
        private string folder;

        [SetUp]
        public void CreateFolder()
        {
            folder = Path.Combine(Path.GetTempPath(), "overdue-kept-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
        }

        [TearDown]
        public void DeleteFolder() => Directory.Delete(folder, true);

        [Test]
        public void ChoicesStartOffAndAreKeptAsMade()
        {
            var file = new ChoicesFile(Path.Combine(folder, "choices.txt"));
            Choices untouched = file.Read();
            Assert.That(untouched.CanSkipScenes || untouched.HasSmoothPictures, Is.False);
            Assert.That(untouched.WaitsForScreen, Is.True);

            file.Write(new Choices { HasSmoothPictures = true, WaitsForScreen = false });

            Choices read = file.Read();
            Assert.That((read.CanSkipScenes, read.HasSmoothPictures, read.WaitsForScreen),
                Is.EqualTo((false, true, false)));
        }

        [Test]
        public void UnknownLinesAndValuesAreLeftOut()
        {
            Choices read = ChoicesFile.Parse("unknown 1\r\nskip_scenes x\r\nSMOOTH_PICTURES 2\r\n");

            Assert.That((read.CanSkipScenes, read.HasSmoothPictures, read.WaitsForScreen),
                Is.EqualTo((false, true, true)));
        }

        [Test]
        public void AFolderChosenIsFoundAgain()
        {
            string install = MadeUpInstall.Create(folder);
            string file = Path.Combine(folder, "game-folder.txt");
            var chosen = new GameFolder(file, string.Empty, new string[0]);
            Assert.That(chosen.Use(folder + "/nothing"), Is.False);
            Assert.That(File.Exists(file), Is.False);

            Assert.That(chosen.Use(install), Is.True);

            string data = Path.Combine(install, "anoxdata");
            Assert.That(chosen.Data, Is.EqualTo(data));
            Assert.That(new GameFolder(file, string.Empty, new string[0]).Data, Is.EqualTo(data));
        }
    }
}
