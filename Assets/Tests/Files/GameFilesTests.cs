using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Overdue.Files;

namespace Overdue.Tests
{
    /// <summary>Which place a file comes from, how paths are written, and lists: sections 1 to 4 of the spec.</summary>
    public sealed class GameFilesTests
    {
        private MadeUpCopy copy;

        [SetUp]
        public void MakeCopy() => copy = new MadeUpCopy();

        [TearDown]
        public void DeleteCopy() => copy.Dispose();

        // ---- Where a file comes from

        [Test]
        public void AFileOnTheDiskGoesBeforeAPatchAndAPatchBeforeTheArchive()
        {
            copy.WriteDat("SOUND", ("a.wav", "archive a"), ("b.wav", "archive b"), ("c.wav", "archive c"));
            copy.WriteZip(1, ("sound/a.wav", "patch a"), ("sound/b.wav", "patch b"));
            copy.Write("sound/a.wav", "disk a");
            IGameFiles files = Open();

            Assert.That(Read(files, "sound/a.wav"), Is.EqualTo("disk a"));
            Assert.That(Read(files, "sound/b.wav"), Is.EqualTo("patch b"));
            Assert.That(Read(files, "sound/c.wav"), Is.EqualTo("archive c"));
            Assert.That(Read(files, "sound/d.wav"), Is.Null);
        }

        [Test]
        public void ThePatchWithTheHighestNumberGoesFirst()
        {
            copy.WriteZip(0, ("maps/a.bsp", "0"), ("maps/b.bsp", "0"), ("maps/c.bsp", "0"));
            copy.WriteZip(3, ("maps/a.bsp", "3"), ("maps/b.bsp", "3"));
            copy.WriteZip(9, ("maps/a.bsp", "9"));
            IGameFiles files = Open();

            Assert.That(new[] { "a", "b", "c" }.Select(name => Read(files, $"maps/{name}.bsp")),
                Is.EqualTo(new[] { "9", "3", "0" }));
        }

        [Test]
        public void AnArchiveHasTheFilesOfTheFolderItIsNamedAfter()
        {
            copy.WriteDat("MAPS", ("hall.bsp", "a map"), ("old/hall.bsp", "an old map"));
            IGameFiles files = Open();

            Assert.That(Read(files, "maps/hall.bsp"), Is.EqualTo("a map"));
            Assert.That(Read(files, "maps/old/hall.bsp"), Is.EqualTo("an old map"));
            Assert.That(Read(files, "hall.bsp"), Is.Null);
            Assert.That(Read(files, "sound/hall.bsp"), Is.Null);
        }

        [Test]
        public void AFileMayLieOutsideAnyFolder()
        {
            copy.WriteZip(1, ("list.txt", "patch"), ("both.txt", "patch"));
            copy.Write("both.txt", "disk");
            IGameFiles files = Open();

            Assert.That(Read(files, "list.txt"), Is.EqualTo("patch"));
            Assert.That(Read(files, "both.txt"), Is.EqualTo("disk"));
        }

        [TestCase("Sound/Deep/A.wav")]
        [TestCase("SOUND/DEEP/B.WAV")]
        [TestCase("sound/deep/c.wav")]
        public void CaseDoesNotMatter(string path)
        {
            copy.WriteDat("SounD", ("DEEP/a.WAV", "it"));
            copy.WriteZip(1, ("sOUND/dEEP/b.wav", "it"));
            copy.Write("SOUND/Deep/C.wav", "it");

            Assert.That(Read(Open(), path), Is.EqualTo("it"));
        }

        [Test]
        public void AFileWrittenLaterIsThereAndOneDeletedIsNot()
        {
            copy.WriteDat("SAVE", ("a.txt", "archive"));
            IGameFiles files = Open();
            Assert.That(Read(files, "save/a.txt"), Is.EqualTo("archive"));

            copy.Write("save/a.txt", "disk");
            Assert.That(Read(files, "save/a.txt"), Is.EqualTo("disk"));
            Assert.That(files.List("save", ".txt").Count, Is.EqualTo(1));

            File.Delete(Path.Combine(copy.Data, "save", "a.txt"));
            Assert.That(Read(files, "save/a.txt"), Is.EqualTo("archive"));
        }

        [Test]
        public void OnlyAFileOnTheDiskHasAPlaceThere()
        {
            copy.WriteDat("MUSIC", ("a.mp3", "archive"));
            copy.WriteZip(1, ("music/b.mp3", "patch"));
            copy.Write("music/c.mp3", "disk");
            IGameFiles files = Open();

            Assert.That(files.TryFind("music/a.mp3", out _), Is.False);
            Assert.That(files.TryFind("music/b.mp3", out _), Is.False);
            Assert.That(files.TryFind("sound/../MUSIC\\c.mp3", out string place), Is.True);
            Assert.That(Path.IsPathRooted(place), Is.True);
            Assert.That(File.ReadAllText(place), Is.EqualTo("disk"));
        }

        [Test]
        public void TheFolderIsTheOneItWasMadeWith() =>
            Assert.That(Path.GetFullPath(Open().Folder), Is.EqualTo(Path.GetFullPath(copy.Data)));

        // ---- Paths

        [TestCase("scripts\\a\\b.s")]
        [TestCase("scripts//a\\/b.s")]
        [TestCase("/scripts/a/b.s/")]
        [TestCase("./scripts/./a/b.s")]
        [TestCase("scripts/none/../a/b.s")]
        [TestCase("scripts/a/c/.././b.s")]
        [TestCase("maps/../scripts/a/b.s")]
        public void APathIsPutInOrder(string path)
        {
            copy.WriteDat("SCRIPTS", ("a/b.s", "it"));
            Assert.That(Read(Open(), path), Is.EqualTo("it"));

            copy.WriteZip(1, ("scripts/a/b.s", "patched"));
            Assert.That(Read(Open(), path), Is.EqualTo("patched"));

            copy.Write("scripts/a/b.s", "loose");
            Assert.That(Read(Open(), path), Is.EqualTo("loose"));
        }

        [TestCase("")]
        [TestCase("/")]
        [TestCase(".")]
        [TestCase("scripts/..")]
        [TestCase("../secret.txt")]
        [TestCase("scripts/../../secret.txt")]
        [TestCase("scripts/../../data/scripts/a.s")]
        [TestCase("C:/secret.txt")]
        [TestCase("c:scripts/a.s")]
        [TestCase("scripts/a.s:b")]
        [TestCase("scripts/a?.s")]
        [TestCase("scripts/*.s")]
        [TestCase("scripts/<a>.s")]
        [TestCase("scripts/\"a\".s")]
        [TestCase("scripts/a|b.s")]
        [TestCase("scripts/a\0.s")]
        [TestCase("scripts/a\n.s")]
        [TestCase("scr?pts/a.s")]
        [TestCase("scripts")]
        public void NoFileIsThereForAnImpossiblePathAndNothingIsThrown(string path)
        {
            copy.Write("scripts/a.s", "it");
            copy.Write("../secret.txt", "not the game's");
            IGameFiles files = Open();

            Assert.That(files.TryRead(path, out _), Is.False);
            Assert.That(files.TryFind(path, out _), Is.False);
        }

        // ---- Lists

        [Test]
        public void AListPutsAllPlacesTogetherAndIsSorted()
        {
            copy.WriteDat("MAPS", ("hall.bsp", ""), ("Zoo.bsp", ""), ("notes.txt", ""), ("old/inner.bsp", ""));
            copy.WriteZip(1, ("maps/Bar.BSP", ""), ("maps/hall.bsp", ""), ("maps/old/other.bsp", ""), ("sound/x.bsp", ""));
            copy.Write("maps/Cave.bsp", "");
            copy.Write("maps/zoo.bsp", "");
            copy.Write("maps/notes.bspx", "");
            IGameFiles files = Open();

            Assert.That(files.List("maps", ".bsp"),
                Is.EqualTo(new[] { "maps/Bar.BSP", "maps/Cave.bsp", "maps/hall.bsp", "maps/zoo.bsp" }));
            Assert.That(files.List("maps/old", ".bsp"), Is.EqualTo(new[] { "maps/old/inner.bsp", "maps/old/other.bsp" }));
            Assert.That(files.List("maps", "").Count, Is.EqualTo(6));
        }

        [Test]
        public void SmallLettersAreSortedAsCapitals()
        {
            copy.WriteDat("OBJECTS", ("a_b.gdb", ""), ("abc.gdb", ""), ("AZ.gdb", ""), ("a1.gdb", ""), ("a-b.gdb", ""));

            Assert.That(Open().List("objects", "").Select(path => path.Substring("objects/".Length)),
                Is.EqualTo(new[] { "a-b.gdb", "a1.gdb", "abc.gdb", "AZ.gdb", "a_b.gdb" }));
        }

        [Test]
        public void ANameIsWrittenAsThePlaceHasItThatComesFirst()
        {
            copy.WriteDat("MAPS", ("ONE.bsp", ""), ("TWO.bsp", ""), ("THREE.bsp", ""));
            copy.WriteZip(1, ("maps/One.bsp", ""), ("maps/Two.bsp", ""));
            copy.Write("maps/one.bsp", "");

            Assert.That(Open().List("maps", ".bsp"),
                Is.EqualTo(new[] { "maps/one.bsp", "maps/THREE.bsp", "maps/Two.bsp" }));
        }

        [Test]
        public void TheFolderOfAListIsPutInOrderAndKeepsItsCase()
        {
            copy.WriteDat("MAPS", ("hall.bsp", ""), ("deep/er.bsp", ""));
            IGameFiles files = Open();

            Assert.That(files.List("MAPS\\", ".bsp"), Is.EqualTo(new[] { "MAPS/hall.bsp" }));
            Assert.That(files.List("x/..//Maps/./Deep", ".BSP"), Is.EqualTo(new[] { "Maps/Deep/er.bsp" }));
        }

        [Test]
        public void FoldersComeFromAllPlacesTooAndOnlyThoseRightInTheFolder()
        {
            copy.WriteDat("OBJECTS", ("a.gdb", ""), ("Monsters/b.gdb", ""), ("Monsters/big/c.gdb", ""), ("tools/d.gdb", ""));
            copy.WriteZip(1, ("objects/monsters/e.gdb", ""), ("objects/bugs/f.gdb", ""));
            copy.Write("objects/Zebras/g.gdb", "");
            IGameFiles files = Open();

            Assert.That(files.Folders("objects"),
                Is.EqualTo(new[] { "objects/bugs", "objects/monsters", "objects/tools", "objects/Zebras" }));
            Assert.That(files.Folders("objects/Monsters"), Is.EqualTo(new[] { "objects/Monsters/big" }));
        }

        [TestCase("none")]
        [TestCase("maps/none")]
        [TestCase("maps/hall.bsp")]
        [TestCase("..")]
        [TestCase("C:")]
        [TestCase("ma?ps")]
        public void AFolderThatIsNotThereIsEmpty(string folder)
        {
            copy.WriteDat("MAPS", ("hall.bsp", ""));
            IGameFiles files = Open();

            Assert.That(files.List(folder, ""), Is.Empty);
            Assert.That(files.Folders(folder), Is.Empty);
        }

        // ---- What goes wrong, and threads

        [Test]
        public void AFolderThatIsNotThereIsRefused() =>
            Assert.Throws<DirectoryNotFoundException>(() => FilesUnderTest.Open(Path.Combine(copy.Data, "none")));

        [TestCase("anox1.zip")]
        [TestCase("SOUND.dat")]
        public void ABrokenArchiveIsRefusedByName(string name)
        {
            copy.Write(name, new byte[64]);

            var error = Assert.Throws<InvalidDataException>(() => Open());
            Assert.That(error.Message, Does.Contain(name));
        }

        [Test]
        public void AnEntryThatIsBrokenIsAnErrorOnlyWhenItIsRead()
        {
            copy.WriteDat("SOUND", ("good.wav", "good"), ("bad.wav", new string('x', 500)));
            string archive = Path.Combine(copy.Data, "SOUND.dat");
            byte[] file = File.ReadAllBytes(archive);
            // The packed entry begins behind the head and the first entry; without its mark it is no packed entry.
            file[16 + "good".Length] = 0;
            File.WriteAllBytes(archive, file);
            IGameFiles files = Open();

            Assert.That(Read(files, "sound/good.wav"), Is.EqualTo("good"));
            Assert.Throws<InvalidDataException>(() => files.TryRead("sound/bad.wav", out _));
        }

        [Test]
        public void ManyThreadsMayAskAtOnce()
        {
            (string Name, string Content)[] entries = Enumerable.Range(0, 40)
                .Select(number => ($"{number}.wav", string.Join(" ", Enumerable.Repeat(number, 3000)))).ToArray();
            copy.WriteDat("SOUND", entries);
            copy.WriteZip(1, entries.Select(entry => ("patched/" + entry.Name, entry.Content)).ToArray());
            IGameFiles files = Open();

            Parallel.For(0, 800, index =>
            {
                (string name, string content) = entries[index % entries.Length];
                Assert.That(Read(files, "sound/" + name), Is.EqualTo(content));
                Assert.That(Read(files, "patched/" + name), Is.EqualTo(content));
            });
        }

        // ---- Helpers

        private static string Read(IGameFiles files, string path) =>
            files.TryRead(path, out byte[] file) ? System.Text.Encoding.GetEncoding(28591).GetString(file) : null;

        private IGameFiles Open() => FilesUnderTest.Open(copy.Data);
    }
}
