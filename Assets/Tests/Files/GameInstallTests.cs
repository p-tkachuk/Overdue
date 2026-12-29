using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Files;

namespace Overdue.Tests
{
    /// <summary>Finding the player's copy of the game.</summary>
    public sealed class GameInstallTests
    {
        [Test]
        public void WhyNoGameNamesWhatIsMissing()
        {
            string install = Path.Combine(Path.GetTempPath(), "overdue-install-why-" + System.Guid.NewGuid().ToString("N"));
            string data = Path.Combine(install, "anoxdata");
            try
            {
                Assert.That(GameInstall.WhyNoGame(" "), Does.StartWith("Write the folder"));
                Assert.That(GameInstall.WhyNoGame(install), Does.StartWith("There is no folder"));
                Directory.CreateDirectory(data);
                Assert.That(GameInstall.WhyNoGame(install), Does.StartWith("No Anachronox in"));
                File.WriteAllText(Path.Combine(data, "MAPS.dat"), string.Empty);
                Assert.That(GameInstall.WhyNoGame($"\"{install}\""),
                    Is.EqualTo($"{data} has only part of the game: GAMEFLOW.dat, MODELS.dat missing."));
                File.WriteAllText(Path.Combine(data, "GAMEFLOW.dat"), string.Empty);
                File.WriteAllText(Path.Combine(data, "MODELS.dat"), string.Empty);
                Assert.That(GameInstall.WhyNoGame(install), Is.Null);
            }
            finally
            {
                if (Directory.Exists(install))
                {
                    Directory.Delete(install, true);
                }
            }
        }

        [Test]
        public void WhatNobodyNamesIsLookedForInSteamAlone()
        {
            string inSteam = Path.Combine("steamapps", "common");
            string[] named = { "Overdue.exe", GameInstall.COMMAND_LINE_SWITCH, "named" };

            string[] found = GameInstall.Candidates(named, new[] { "chosen" }).ToArray();

            Assert.That(found.Take(2), Is.EqualTo(new[] { "named", "chosen" }));
            Assert.That(found.Skip(2), Is.Not.Empty.And.All.Contains(inSteam));
        }

        [Test]
        public void SteamsLibraryListAndAnInstallFolderLeadToTheData()
        {
            const string listing = "\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"C:\\\\Program Files (x86)\\\\Steam\"\n" +
                "\t\t\"apps\"\n\t\t{\n\t\t\t\"228980\"\t\t\"151957079\"\n\t\t}\n\t}\n\t\"1\"\n\t{\n" +
                "\t\t\"path\"\t\t\"D:\\\\SteamLibrary\"\n\t}\n}\n";
            CollectionAssert.AreEqual(
                new[] { @"C:\Program Files (x86)\Steam", @"D:\SteamLibrary" },
                GameInstall.ReadLibraryFolders(listing).Where(path => path.Contains("\\")).ToArray());

            string install = Path.Combine(Path.GetTempPath(), "overdue-install-test-" + System.Guid.NewGuid().ToString("N"));
            string data = Path.Combine(install, "anoxdata");
            try
            {
                Directory.CreateDirectory(data);
                Assert.IsNull(GameInstall.ToDataFolder(install));
                foreach (string name in new[] { "MAPS.dat", "GAMEFLOW.dat", "MODELS.dat" })
                {
                    File.WriteAllBytes(Path.Combine(data, name), new byte[0]);
                }

                Assert.AreEqual(Path.GetFullPath(data), GameInstall.ToDataFolder(install));
                Assert.AreEqual(Path.GetFullPath(data), GameInstall.ToDataFolder(data));
                Assert.AreEqual(
                    Path.GetFullPath(data),
                    GameInstall.Find(new[] { "Overdue.exe", GameInstall.COMMAND_LINE_SWITCH, install }, "Z:/nothing"));
            }
            finally
            {
                Directory.Delete(install, true);
            }
        }
    }
}
