using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Levels;
using Overdue.Pictures;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// The list of saved games over two folders on the disk, that of the program and that of the game. Writes below the
    /// temp folder, and deletes that at the end. A picture is one byte, how wide it is, and none of 0 can be read.
    /// </summary>
    internal sealed class SavedGamesStage : IDisposable
    {
        public const string USER = "somebody";

        private const int FIRST_YEAR = 2001;

        // The slot of the save that is always the last in the list, and the width of its picture.
        private const int LAST_SLOT = 5555, LAST_WIDTH = 99;

        private readonly string root = Path.Combine(Path.GetTempPath(), "overdue-saved-" + Guid.NewGuid());

        public SavedGamesStage()
        {
            Files = new FilesOnDisk(Path.Combine(root, "game"));
            Games = FlowUnderTest.CreateSavedGames(
                Files, Saves, Pictures, new FlowSettings(new Dictionary<string, string>(), () => User),
                OwnFolder, Log.Add);
        }

        public ISavedGames Games { get; }

        /// <summary>Those of the game's folder.</summary>
        public FilesOnDisk Files { get; }

        public CountedSaves Saves { get; } = new CountedSaves();

        public PicturesOfOneByte Pictures { get; } = new PicturesOfOneByte();

        public string User { get; set; } = USER;

        public List<string> Log { get; } = new List<string>();

        public string OwnFolder => Path.Combine(root, "own");

        /// <summary>Puts a file into the folder of the program.</summary>
        /// <param name="path">Behind the folder of the saves.</param>
        /// <param name="day">When it was written: this day of January 2001, by the clock on the wall.</param>
        public void Ours(string path, byte[] file, int day) => Put(OwnFolder, path, file, day);

        /// <summary>The same in the folder of the game.</summary>
        public void TheGames(string path, byte[] file, int day) => Put(Files.Folder, path, file, day);

        public string PlaceOfOurs(string path) => Path.Combine(OwnFolder, "save", path);

        public static DateTime Day(int day) => new DateTime(FIRST_YEAR, 1, day, 12, 0, 0, DateTimeKind.Local);

        /// <summary>The slots of the list, in its order; null for one without.</summary>
        public int?[] Slots() => Games.All().Select(game => game.Slot).ToArray();

        /// <summary>The one in a slot, which has to be there.</summary>
        public SavedGame In(int slot)
        {
            SavedGame found = Games.All().SingleOrDefault(game => game.Slot == slot);
            Assert.That(found, Is.Not.Null, $"Slot {slot} is not in the list.");
            return found;
        }

        /// <summary>The width of the picture of the one in a slot when all have been read; null for none.</summary>
        public int? WidthIn(int slot)
        {
            // They are read in the order of the list. This one is another each time, and so it is read anew.
            string place = PlaceOfOurs($"{USER}/anoxsave{LAST_SLOT}.sav");
            int longer = File.Exists(place) ? (int)new FileInfo(place).Length : 1;
            Ours($"{USER}/anoxsave{LAST_SLOT}.sav", FlowSaves.FileOf("yard", new string('.', longer)), 1);
            Ours($"{USER}/photos/anoxsaveshot{LAST_SLOT}.tga", new byte[] { LAST_WIDTH }, 1);
            File.SetLastWriteTime(place, Day(1).AddYears(-1));

            IReadOnlyList<SavedGame> all = Games.All();
            Assert.That(all[all.Count - 1].Slot, Is.EqualTo(LAST_SLOT));
            Assert.That(WaitForPicture(Games, all[all.Count - 1]).Width, Is.EqualTo(LAST_WIDTH));
            return Games.PictureOf(all.Single(game => game.Slot == slot))?.Width;
        }

        /// <summary>The picture of a game, which there has to be, as soon as it has been read.</summary>
        public static Picture WaitForPicture(ISavedGames games, SavedGame game)
        {
            Assert.That(
                SpinWait.SpinUntil(() => games.PictureOf(game) != null, TimeSpan.FromSeconds(10)), Is.True,
                $"The picture of slot {game.Slot} does not come.");
            return games.PictureOf(game);
        }

        public void Dispose()
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }

        private static void Put(string folder, string path, byte[] file, int day)
        {
            string place = Path.Combine(folder, "save", path);
            Directory.CreateDirectory(Path.GetDirectoryName(place));
            File.WriteAllBytes(place, file);
            File.SetLastWriteTime(place, Day(day));
        }
    }

    /// <summary>Reads made-up saves, and counts how many.</summary>
    internal sealed class CountedSaves : ISaves
    {
        private readonly FlowSaves saves = new FlowSaves();

        public int Reads { get; set; }

        public ISave Read(byte[] file)
        {
            Reads++;
            return saves.Read(file);
        }

        public byte[] Write(Story story, Level level, string comment) => throw new NotSupportedException();

        public byte[] Write(
            Story story, Level level, string comment, string line, DateTime written, bool keepsGone = false) =>
            throw new NotSupportedException();
    }

    /// <summary>Files that lie in a folder, and some that are only in an archive.</summary>
    internal sealed class FilesOnDisk : IGameFiles
    {
        public FilesOnDisk(string folder)
        {
            Folder = folder;
        }

        public string Folder { get; }

        public Dictionary<string, byte[]> Archive { get; } =
            new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        public bool TryRead(string path, out byte[] file)
        {
            file = TryFind(path, out string place) ? File.ReadAllBytes(place) : null;
            return file != null || Archive.TryGetValue(path, out file);
        }

        public bool TryFind(string path, out string place)
        {
            place = Path.Combine(Folder, path);
            bool isThere = File.Exists(place);
            place = isThere ? place : null;
            return isThere;
        }

        public IReadOnlyList<string> List(string folder, string ending)
        {
            string place = Path.Combine(Folder, folder);
            IEnumerable<string> onDisk = Directory.Exists(place)
                ? Directory.GetFiles(place).Select(path => folder + "/" + Path.GetFileName(path))
                : new string[0];
            return onDisk.Concat(Archive.Keys.Where(path => path.StartsWith(folder + "/")))
                .Where(path => path.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public IReadOnlyList<string> Folders(string folder) => throw new NotSupportedException();
    }

    /// <summary>Reads made-up pictures, counts how many, and can be told to wait before each.</summary>
    internal sealed class PicturesOfOneByte : IPictures
    {
        private int reads;

        public int Reads => Volatile.Read(ref reads);

        /// <summary>As long as this is not set, none is read.</summary>
        public ManualResetEventSlim MayRead { get; } = new ManualResetEventSlim(true);

        public Picture Missing => throw new NotSupportedException();

        public Picture Read(string name) => throw new NotSupportedException();

        public Picture Decode(string path, byte[] file)
        {
            Assert.That(path, Does.EndWith(".tga").IgnoreCase);
            MayRead.Wait(TimeSpan.FromSeconds(10));
            Interlocked.Increment(ref reads);
            return file[0] > 0
                ? new Picture(file[0], 1, new byte[file[0] * Picture.PIXEL_SIZE], false)
                : throw new InvalidDataException("It is no picture.");
        }

        public byte[] Write(Picture picture) => throw new NotSupportedException();
    }
}
