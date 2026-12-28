using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Basics;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Section 8 of the spec: the photographs beside the save of a slot.</summary>
    public class PhotographFileTests
    {
        private const string FOLDER = "save/somebody/photos/anoxsave7/";

        private const string LIST =
            "               guard               (null)               3:1234 \n"
            + "a_class_with_a_long_name a_name_with_a_long_text                    1 \n";

        private FlowStage stage;

        [SetUp]
        public void SetUp() => stage = new FlowStage();

        [TearDown]
        public void TearDown() => stage.Dispose();

        [Test]
        public void ThoseOfTheStoryAreWrittenBesideTheSave()
        {
            stage.Story.Photographs[0] = Photo(
                5, new Photographed("guard", null, "3:1234"),
                new Photographed("a_class_with_a_long_name", "a_name_with_a_long_text", "1"));
            stage.Story.Photographs[11] = Photo(6);

            Assert.That(stage.Flow.Save(7), Is.True);
            Assert.That(stage.Written(), Is.EqualTo(new[]
            {
                "save/somebody/anoxsave7.sav", FOLDER + "photo01.dat", FOLDER + "photo01.tga", FOLDER + "photo12.dat",
                FOLDER + "photo12.tga",
            }));
            Assert.That(stage.Read(FOLDER + "photo01.tga"), Is.EqualTo(FlowPictures.FileOf(5)));
            Assert.That(GameText.ENCODING.GetString(stage.Read(FOLDER + "photo01.dat")), Is.EqualTo(LIST));
            Assert.That(stage.Read(FOLDER + "photo12.dat"), Is.Empty);
        }

        [Test]
        public void ThoseOfAnOlderSaveDoNotStay()
        {
            stage.Story.Photographs[0] = Photo(5);
            stage.Story.Photographs[1] = Photo(6);
            stage.Flow.Save(7);
            stage.Story.Photographs[0] = null;
            stage.Story.Photographs[1] = Photo(8);
            stage.Flow.Save(7);

            Assert.That(stage.Written().Skip(1), Is.EqualTo(new[] { FOLDER + "photo02.dat", FOLDER + "photo02.tga" }));
            Assert.That(stage.Read(FOLDER + "photo02.tga"), Is.EqualTo(FlowPictures.FileOf(8)));
        }

        [Test]
        public void WithoutTheSaveNothingOfItIsWritten()
        {
            stage.Story.Photographs[0] = Photo(5);
            stage.Flow.Save(7);
            stage.Story.Photographs[0] = Photo(6);
            using (stage.Occupy("save/somebody/anoxsave7.sav"))
            {
                Assert.That(stage.Flow.Save(7), Is.False);
            }

            Assert.That(stage.Read(FOLDER + "photo01.tga"), Is.EqualTo(FlowPictures.FileOf(5)));
        }

        [Test]
        public void TheGameIsSavedAlsoWithoutThem()
        {
            stage.Write("save/somebody/photos", new byte[1]);
            stage.Story.Photographs[0] = Photo(5);
            Assert.That(stage.Flow.Save(7), Is.True);
            Assert.That(stage.Log, Is.Not.Empty);
        }

        [TestCase("7")]
        [TestCase("anoxsave7")]
        [TestCase("somebody/7")]
        public void ASaveOfTheGamesFolderHasThoseBesideIt(string name)
        {
            stage.Install("somebody/anoxsave7");
            stage.Files.All[FOLDER + "photo01.tga"] = FlowPictures.FileOf(5);
            stage.Files.All[FOLDER + "photo01.dat"] = GameText.ENCODING.GetBytes(LIST);
            stage.Files.All[FOLDER + "photo03.tga"] = FlowPictures.FileOf(6);
            stage.Files.All[FOLDER + "photo03.dat"] = GameText.ENCODING.GetBytes("a\tb\r\n  c d e");
            stage.Files.All[FOLDER + "photo04.tga"] = FlowPictures.FileOf(7);
            stage.Files.All[FOLDER + "photo05.tga"] = new byte[] { 1 };
            stage.Files.All[FOLDER + "photo05.dat"] = GameText.ENCODING.GetBytes(LIST);
            stage.Files.All[FOLDER + "photo06.dat"] = GameText.ENCODING.GetBytes(LIST);
            stage.Story.Photographs[8] = Photo(9);

            stage.Flow.Load(name);
            stage.Travel();

            Assert.That(Shown(), Is.EqualTo(new[]
            {
                "1: 5 wide, guard - 3:1234, a_class_with_a_long_name a_name_with_a_long_text 1",
                "3: 6 wide, a b c", "4: 7 wide, ",
            }));
        }

        [Test]
        public void ASaveOfOursHasOurs()
        {
            stage.Story.Photographs[2] = Photo(5, new Photographed("guard", "gate", "3:1234"));
            stage.Flow.Save(7);
            stage.Install("somebody/anoxsave7");
            stage.Files.All[FOLDER + "photo01.tga"] = FlowPictures.FileOf(6);
            stage.Story.Photographs[2] = null;

            stage.Flow.Load("7");
            stage.Travel();
            Assert.That(stage.Story.Photographs[0], Is.Null);
            Assert.That(stage.Story.Photographs[2].Picture.Width, Is.EqualTo(5));
        }

        [Test]
        public void TheyStayWithTheStoryFromLevelToLevel()
        {
            stage.Install("somebody/anoxsave7");
            stage.Files.All[FOLDER + "photo01.tga"] = FlowPictures.FileOf(5);
            stage.Flow.Load("7");
            stage.Travel();
            Photograph taken = stage.Story.Photographs[1] = Photo(6);

            stage.Flow.Go("yard", null);
            stage.Travel();
            Assert.That(stage.Story.Photographs[1], Is.SameAs(taken));
            Assert.That(stage.Story.Photographs[0].Picture.Width, Is.EqualTo(5));
        }

        [Test]
        public void TheSaveOfAStoryAloneHasNone()
        {
            const string NAME = "newsave000000A0";
            stage.Files.All[$"save/somebody/{NAME}.sav"] =
                FlowSaves.FileOfStory("map hall", "comment", stage.Now);
            stage.Files.All[FOLDER + "photo01.tga"] = FlowPictures.FileOf(5);

            Assert.That(stage.Flow.Load(NAME), Is.True);
            stage.Travel();
            Assert.That(Shown(), Is.Empty);
        }

        private static Photograph Photo(int width, params Photographed[] seen) =>
            new Photograph(FlowPictures.Of(width), seen);

        // Each photograph of the story, with its number and with three words for everybody who is seen.
        private IEnumerable<string> Shown()
        {
            for (int place = 0; place < Photographs.COUNT; place++)
            {
                if (stage.Story.Photographs[place] is Photograph one)
                {
                    IEnumerable<string> seen = one.Seen.Select(
                        who => $"{who.ClassName ?? "-"} {who.TargetName ?? "-"} {who.Sequence ?? "-"}");
                    yield return $"{place + 1}: {one.Picture.Width} wide, {string.Join(", ", seen)}";
                }
            }
        }
    }
}
