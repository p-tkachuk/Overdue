using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>The list of the small games: how one comes to it, and the two files.</summary>
    [TestFixture]
    public sealed class ModGameTests
    {
        private const string ZEBRA = "ARCADE\r\nname=Zebra\r\nscript=zebra\r\nswitch=1:1\r\n";

        private ModStage stage;

        [SetUp]
        public void SetUp() => stage = new ModStage();

        [TearDown]
        public void TearDown() => stage.Dispose();

        [Test]
        public void ThereAreNoneWithoutAFile()
        {
            stage.Open();

            Assert.That(stage.Games, Is.Empty);
            Assert.That(stage.Log, Is.Empty, "that is nothing to tell of");
        }

        [Test]
        public void AGameThatWasPlayedAtItsMachineIsOnTheListFromThenOn()
        {
            stage.Register("Pinball", "pinball", "50:1", "Up!", "graphics/pinball.tga");
            stage.Open();
            Assert.That(stage.Games, Is.EqualTo(new[] { "Pinball" }));

            stage.Restart();
            stage.Open();
            Assert.That(stage.Games, Is.EqualTo(new[] { "Pinball" }), "in the next run of the program");

            stage.Choose("games", 0);
            Assert.That(
                stage.Under(), Has.Some.StartsWith("picture graphics/pinball.tga").And.Some.EndsWith(": Up!"));
            stage.Start("games", 0);
            stage.Taken();
            stage.Desk.BeGone();
            Assert.That(stage.Taken(), Is.EqualTo("line loadape pinball; line invoke 50:1"));
        }

        [Test]
        public void ItsRecordComesToTheEndOfTheOwnFile()
        {
            stage.WriteOwn(ZEBRA);

            stage.Register("Pinball", "pinball", "50:1", "Up!", "graphics/pinball.tga");
            stage.Register("Dice", "dicegame", "60:2");

            Assert.That(stage.ReadOwn(), Is.EqualTo(new[]
            {
                "ARCADE", "name=Zebra", "script=zebra", "switch=1:1",
                "ARCADE", "name=Pinball", "script=pinball", "switch=50:1", "desc=Up!", "shot=graphics/pinball.tga",
                "ARCADE", "name=Dice", "script=dicegame", "switch=60:2",
            }));
        }

        [Test]
        public void ItsRecordBeginsOnALineOfItsOwn()
        {
            stage.WriteOwn(ZEBRA.TrimEnd());

            stage.Register("Dice", "dicegame", "60:2");

            Assert.That(stage.ReadOwn(), Is.EqualTo(new[]
            {
                "ARCADE", "name=Zebra", "script=zebra", "switch=1:1",
                "ARCADE", "name=Dice", "script=dicegame", "switch=60:2",
            }));
        }

        [Test]
        public void AValueKeepsToOneLine()
        {
            stage.Register("Pinball", "pinball", "50:1", "Up!\nAnd down!\r\nAnd up!", "graphics/pinball.tga");

            Assert.That(stage.ReadOwn().Skip(4), Is.EqualTo(new[]
            {
                "desc=Up! And down! And up!", "shot=graphics/pinball.tga",
            }));
        }

        [Test]
        public void AFileCanHaveManyRecords()
        {
            string[] names = { "Ball", "Cards", "Dice", "Pinball" };
            stage.WriteGames(string.Concat(names.Select(name => $"ARCADE\nname={name}\nscript=a\nswitch=1:1\n")));
            stage.Open();

            Assert.That(stage.Games, Is.EqualTo(names));
        }

        [Test]
        public void ANameThatIsKnownChangesNothing()
        {
            stage.WriteGames(ZEBRA);
            stage.Register("Pinball", "pinball", "50:1");

            stage.Register("PINBALL", "other", "70:1");
            stage.Register("zebra", "other", "70:1");
            stage.Open();

            Assert.That(stage.Games, Is.EqualTo(new[] { "Zebra", "Pinball" }));
            Assert.That(stage.ReadOwn(), Has.Length.EqualTo(4), "nor is it written again");
        }

        [Test]
        public void ALineWithoutAFileOrAnEntryChangesNothing()
        {
            stage.Register("Pinball", "pinball");
            stage.Register("Pinball", "pinball", string.Empty);
            stage.Register("Pinball", string.Empty, "50:1");
            stage.Open();

            Assert.That(stage.Games, Is.Empty);
            Assert.That(stage.ReadOwn(), Is.Empty);
        }

        [Test]
        public void ItsWordsCanBeTheNamesOfTexts()
        {
            stage.Register("$Pinball", "$pinball", "$50:1");
            stage.Open();

            Assert.That(stage.Games, Is.EqualTo(new[] { "Pinball" }));
        }

        [Test]
        public void TheGamesOfBothFilesAreSortedByName()
        {
            stage.WriteGames(ZEBRA + "ARCADE\nname=ball\nscript=a\nswitch=1:1\n");
            stage.WriteOwn("ARCADE\nname=Dice\nscript=b\nswitch=1:1\nARCADE\nname=Ape\nscript=c\nswitch=1:1\n");
            stage.Register("Cards", "cards", "1:1");
            stage.Open();

            Assert.That(
                stage.Games, Is.EqualTo(new[] { "Ape", "ball", "Dice", "Zebra", "Cards" }), "a new one stands last");
        }

        [Test]
        public void OfTwoWithOneNameTheGamesOwnFileCounts()
        {
            stage.WriteGames(ZEBRA);
            stage.WriteOwn("ARCADE\nname=ZEBRA\nscript=other\nswitch=2:2\n");
            stage.Open();

            Assert.That(stage.Games, Is.EqualTo(new[] { "Zebra" }));
        }

        [TestCase("ARCADE\nname=Ball\nscript=a\nswitch=1:1", "Ball", "the last line has no end")]
        [TestCase("arcade\n Name = Ball \nscript\t=\ta\nSWITCH=1:1\n", "Ball", "blanks and the case do not count")]
        [TestCase("ARCADE 1\nname of it=Ball\nscripts=a\nswitches=1:1\n", "Ball", "only the beginning of a name does")]
        [TestCase("ARCADE\nname=A=B\nscript=a\nswitch=1:1\n", "A=B", "the first sign counts")]
        [TestCase("ARCADE\nname=Ball\nname=Dice\nscript=a\nswitch=1:1\n", "Ball", "the first one counts")]
        [TestCase("ARCADE\n\nlevel=3\nnothing\nname=Ball\nscript=a\nswitch=1:1\n", "Ball", "other lines do not count")]
        [TestCase("name=Dice\nARCADE\nname=Ball\nscript=a\nswitch=1:1\n", "Ball", "nor does what no record has")]
        [TestCase("ARCADE\nname=Ball\nswitch=1:1\n", "", "without a file")]
        [TestCase("ARCADE\nname=Ball\nscript=a\nswitch=\n", "", "without an entry")]
        [TestCase("ARCADE\nname=Ball\nscript=\nswitch=1:1\n", "", "with an empty one")]
        [TestCase("ARCADE\nscript=a\nswitch=1:1\n", "", "without a name")]
        [TestCase("PLANET\nname=Ball\nscript=a\nswitch=1:1\n", "", "of another kind")]
        [TestCase("ARCADE\nname=Ball\nPLANET\nscript=a\nswitch=1:1\n", "", "the next record has begun")]
        public void AFileIsReadLikeThis(string text, string names, string why)
        {
            stage.WriteGames(text);
            stage.Open();

            Assert.That(string.Join("|", stage.Games), Is.EqualTo(names), why);
        }

        [Test]
        public void AnEmptyNameIsAName()
        {
            stage.WriteGames("ARCADE\nname=\nscript=a\nswitch=1:1\nARCADE\nname=Ball\nscript=a\nswitch=1:1\n");
            stage.Open();

            Assert.That(stage.Games, Is.EqualTo(new[] { string.Empty, "Ball" }));
        }

        [Test]
        public void LettersAreThoseOfTheGame()
        {
            const string NAME = "Se\u00F1or";
            stage.WriteGames($"ARCADE\nname={NAME} 1\nscript=a\nswitch=1:1\n");
            stage.WriteOwn($"ARCADE\nname={NAME} 2\nscript=a\nswitch=1:1\n");
            stage.Register(NAME + " 3", "a", "1:1");
            stage.Open();

            Assert.That(stage.Games, Is.EqualTo(new[] { NAME + " 1", NAME + " 2", NAME + " 3" }));
            Assert.That(stage.ReadOwn(), Has.Some.EqualTo($"name={NAME} 3"));
        }

        [Test]
        public void AnOwnFileThatCannotBeReadIsSaidToTheLog()
        {
            stage.WriteOwn(ZEBRA);
            stage.WriteGames("ARCADE\nname=Ball\nscript=a\nswitch=1:1\n");
            using (new FileStream(stage.OwnPath, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                stage.Open();
            }

            Assert.That(stage.Log, Has.Count.EqualTo(1));
            Assert.That(stage.Games, Is.EqualTo(new[] { "Ball" }), "all goes on");
        }

        [Test]
        public void AGameThatCannotBeWrittenIsOnTheListAllTheSame()
        {
            // Where the folder should be there is a file.
            File.WriteAllText(stage.Folder, string.Empty);

            stage.Register("Ball", "ball", "50:1");
            stage.Open();

            Assert.That(stage.Log, Has.Count.EqualTo(1));
            Assert.That(stage.Games, Is.EqualTo(new[] { "Ball" }));
        }
    }
}
