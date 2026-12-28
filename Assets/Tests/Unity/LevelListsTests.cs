using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Overdue.Files;
using Overdue.Tools.Flying;

namespace Overdue.Tests
{
    /// <summary>Which music and scenes the flight through maps lists for a map.</summary>
    public sealed class LevelListsTests
    {
        [Test]
        public void TheTracksThatItsDialogsNameComeFirstAndItsScenesAreThoseWithItsName()
        {
            var files = new Installed(
                ("gameflow/town.ape", "\x3 playlevelmusic mp3/Town/Day.mp3\0\x7playlevelmusic mp3\\town\\day.mp3 1\0"),
                ("MUSIC/MP3/TOWN/DAY.MP3", string.Empty),
                ("MUSIC/MP3/BATTLE.MP3", string.Empty),
                ("scripts/town_b.s", string.Empty),
                ("scripts/town_a.s", string.Empty),
                ("scripts/townhall_c.s", string.Empty));

            Assert.That(
                LevelLists.Tracks(files, "town_").Select(track => (track.Name, track.IsOfMap)),
                Is.EqualTo(new[] { ("mp3/town/day.mp3", true), ("mp3/battle.mp3", false) }));
            Assert.That(LevelLists.Scenes(files, "town_"), Is.EqualTo(new[] { "town_a", "town_b" }));
            Assert.That(LevelLists.Tracks(files, "hill").Select(track => track.IsOfMap), Is.All.False);
        }

        private sealed class Installed : IGameFiles
        {
            private const StringComparison ANY_CASE = StringComparison.OrdinalIgnoreCase;

            private readonly Dictionary<string, byte[]> all;

            public Installed(params (string Path, string Words)[] files)
            {
                all = files.ToDictionary(
                    file => file.Path, file => Encoding.ASCII.GetBytes(file.Words), StringComparer.OrdinalIgnoreCase);
            }

            public string Folder => throw new NotSupportedException();

            public bool TryRead(string path, out byte[] file) => all.TryGetValue(path, out file);

            public bool TryFind(string path, out string place) => throw new NotSupportedException();

            public IReadOnlyList<string> List(string folder, string ending) => all.Keys
                .Where(path => path.StartsWith(folder + "/", ANY_CASE) && path.EndsWith(ending, ANY_CASE)
                    && path.IndexOf('/', folder.Length + 1) < 0).ToList();

            public IReadOnlyList<string> Folders(string folder) => all.Keys
                .Where(path => path.StartsWith(folder + "/", ANY_CASE) && path.IndexOf('/', folder.Length + 1) > 0)
                .Select(path => path.Substring(0, path.IndexOf('/', folder.Length + 1))).Distinct().ToList();
        }
    }
}
