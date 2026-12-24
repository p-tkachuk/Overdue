using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using NUnit.Framework;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>Names of models, reading their files, surfaces, and sequences.</summary>
    public sealed class ModelTests
    {
        [TestCase("models/town/clerk.md2", "models/town/clerk.md2", null)]
        [TestCase("models/clerk.mda!SUIT", "models/clerk.mda", "SUIT")]
        [TestCase("models/clerk.mda!SUITED", "models/clerk.mda", "SUIT")]
        [TestCase("models/clerk.mda!no", "models/clerk.mda", "no")]
        [TestCase("models/clerk.mda!", "models/clerk.mda", null)]
        [TestCase("models/oh!/clerk.mda", "models/oh!/clerk.mda", null)]
        public void ANameIsAFileAndALook(string written, string path, string look)
        {
            ModelName name = new MadeUpGame().Models.Name(written);

            Assert.That(name.Path, Is.EqualTo(path));
            Assert.That(name.Look, Is.EqualTo(look));
        }

        [Test]
        public void AModelThatIsNotThereIsNull() =>
            Assert.That(new MadeUpGame().Models.Read("models/nobody.md2"), Is.Null);

        [Test]
        public void TheContentSaysWhatAFileIsAndNotItsEnding()
        {
            var game = new MadeUpGame();
            game.Files.All["models/a.md2"] = Encoding.ASCII.GetBytes("MDA1\nbasemodel models/b.mda\n");
            game.Files.All["models/b.mda"] = MadeUpModel.Triangle().ToFile();

            Assert.That(game.Models.Read("models/a.md2").PlaceCount, Is.EqualTo(3));
            Assert.That(game.Models.Read("models/b.mda").PlaceCount, Is.EqualTo(3));
        }

        [Test]
        public void AFileOfAnotherKindIsRefused()
        {
            var game = new MadeUpGame();
            game.Files.All["models/a.md2"] = Encoding.ASCII.GetBytes("Dear Sir or Madam, " + new string('x', 200));
            game.Files.All["models/b.md2"] = new byte[0];

            Assert.Throws<InvalidDataException>(() => game.Models.Read("models/a.md2"));
            Assert.Throws<InvalidDataException>(() => game.Models.Read("models/b.md2"));
        }

        [TestCase(8, 0)]
        [TestCase(16, 0)]
        [TestCase(15, 3)]
        public void AnUnknownVersionOrPackingIsRefused(int version, int packing)
        {
            MadeUpModel made = MadeUpModel.Triangle();
            made.Version = version;
            made.Packing = packing;

            Assert.Throws<InvalidDataException>(() => new MadeUpGame().Read(made));
        }

        [Test]
        public void AFrameOfAnotherSizeIsRefused()
        {
            MadeUpModel made = MadeUpModel.Triangle();
            made.WrongSize = 3;

            Assert.Throws<InvalidDataException>(() => new MadeUpGame().Read(made));
        }

        [Test]
        public void ADamagedFileIsReadOrRefusedAndNothingElse()
        {
            byte[] whole = Lively().ToFile();
            var random = new Random(5);
            for (int round = 0; round < 3000; round++)
            {
                byte[] file = whole.Take(round % 3 == 0 ? random.Next(whole.Length) : whole.Length).ToArray();
                for (int change = 0; change < round % 4 && file.Length > 0; change++)
                {
                    int at = random.Next(round % 2 == 0 ? Math.Min(96, file.Length) : file.Length);
                    file[at] = (byte)(random.Next(3) == 0 ? 255 : random.Next(256));
                }

                var game = new MadeUpGame();
                game.Files.All[MadeUpGame.PATH] = file;
                try
                {
                    IModel model = game.Models.Read(MadeUpGame.PATH);
                    MadeUpGame.NormalsOf(model, new Moment(0, 1, 0.5f));
                    model.BoxOf(1);
                    model.Look(null, _ => true);
                }
                catch (InvalidDataException)
                {
                }
            }
        }

        [Test]
        public void AStripThatNamesAPlaceTheModelDoesNotHaveIsDamage()
        {
            MadeUpModel made = Square();
            made.Surfaces.Add(new MadeUpSurface("coat.bmp").Strip((0, 0, 0), (1, 0, 0), (5, 0, 0)));

            Assert.Throws<InvalidDataException>(() => new MadeUpGame().Read(made));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void ASpotOnATriangleThatIsNotThereIsDamage(int triangle)
        {
            MadeUpModel made = MadeUpModel.Triangle();
            made.Spots.Add(("hand", triangle));

            Assert.Throws<InvalidDataException>(() => new MadeUpGame().Read(made));
        }

        [Test]
        public void AStripTurnsEverySecondTriangleRound()
        {
            MadeUpModel made = Square();
            made.Surfaces.Add(new MadeUpSurface("coat.bmp")
                .Strip((0, 0, 0), (1, 0, 0), (2, 0, 0), (3, 0, 0), (4, 0, 0)));

            Assert.That(MadeUpGame.TrianglesOf(new MadeUpGame().Read(made).Surfaces[0]),
                Is.EqualTo(new[] { "0 1 2", "1 3 2", "2 3 4" }));
        }

        [Test]
        public void ANegativeNumberGivesTrianglesAboutTheFirstCorner()
        {
            MadeUpModel made = Square();
            made.Surfaces.Add(new MadeUpSurface("coat.bmp").Fan((4, 0, 0), (0, 0, 0), (1, 0, 0), (2, 0, 0), (3, 0, 0)));

            Assert.That(MadeUpGame.TrianglesOf(new MadeUpGame().Read(made).Surfaces[0]),
                Is.EqualTo(new[] { "0 1 4", "1 2 4", "2 3 4" }));
        }

        [Test]
        public void SurfacesFollowEachOther()
        {
            MadeUpModel made = Square();
            made.Surfaces.Add(new MadeUpSurface("coat.bmp")
                .Strip((0, 0, 0), (1, 0, 0), (2, 0, 0)).Fan((0, 0, 0), (2, 0, 0), (3, 0, 0)));
            made.Surfaces.Add(new MadeUpSurface("hat.bmp").Strip((1, 0, 0), (2, 0, 0), (4, 0, 0)));
            IModel model = new MadeUpGame().Read(made);

            Assert.That(model.Surfaces.Count, Is.EqualTo(2));
            Assert.That(MadeUpGame.TrianglesOf(model.Surfaces[0]), Is.EqualTo(new[] { "0 1 2", "0 2 3" }));
            Assert.That(MadeUpGame.TrianglesOf(model.Surfaces[1]), Is.EqualTo(new[] { "1 2 4" }));
        }

        [Test]
        public void ACornerIsGivenOnceForEachPlaceOnThePicture()
        {
            MadeUpModel made = Square();
            made.Surfaces.Add(new MadeUpSurface("coat.bmp")
                .Strip((0, 0, 0), (1, 0.5f, 0), (2, 0.5f, 1.5f)).Fan((0, 0, 0), (2, 0.5f, 1.5f), (3, -2, 1))
                .Strip((0, 0.25f, 0), (2, 0.5f, 1.5f), (4, 0, 0)));
            ModelSurface surface = new MadeUpGame().Read(made).Surfaces[0];

            Assert.That(surface.Corners.Count, Is.EqualTo(6));
            Assert.That(surface.Corners.Count(corner => corner.Place == 0), Is.EqualTo(2));
            Assert.That(surface.Corners.Single(corner => corner.Place == 2).OnPicture,
                Is.EqualTo(new Vector2(0.5f, 1.5f)));
            Assert.That(surface.Corners.Single(corner => corner.Place == 3).OnPicture, Is.EqualTo(new Vector2(-2, 1)));
        }

        [Test]
        public void FramesOfOneNameAreASequence()
        {
            IModel model = new MadeUpGame().Read(MadeUpModel.Triangle(
                Frame("walk_a_01"), Frame("walk_a_02"), Frame("Walk_B_01"), Frame("wave_a_1"), Frame("wave_a_2"),
                Frame("wave_a_3")));

            Assert.That(model.FrameCount, Is.EqualTo(6));
            Assert.That(model.Sequences.Select(one => $"{one.Name} {one.First} {one.Count}"),
                Is.EqualTo(new[] { "walk_a 0 2", "walk_b 2 1", "wave_a 3 3" }));
        }

        [Test]
        public void FramesWithoutTheMarkAreInNoSequence()
        {
            IModel model = new MadeUpGame().Read(MadeUpModel.Triangle(
                Frame("door1"), Frame("open_01"), Frame(""), Frame("shut_01"), Frame("shut_02")));

            Assert.That(model.Sequences.Select(one => $"{one.Name} {one.First} {one.Count}"),
                Is.EqualTo(new[] { "open 1 1", "shut 3 2" }));
        }

        [Test]
        public void OnlyFifteenLettersOfAFramesNameCount()
        {
            IModel model = new MadeUpGame().Read(MadeUpModel.Triangle(
                Frame("wave_politely_a_"), Frame("wave_politely_b_")));

            Assert.That(model.Sequences.Select(one => $"{one.Name} {one.First} {one.Count}"),
                Is.EqualTo(new[] { "wave_politely 0 2" }));
        }

        [Test]
        public void ABlankAtTheEndOfASequencesNameBelongsToIt()
        {
            IModel model = new MadeUpGame().Read(MadeUpModel.Triangle(
                Frame("wave_a_01"), Frame("wave_a _01"), Frame("wave_a _02")));

            Assert.That(model.Sequences.Select(one => $"{one.Name}, {one.First} {one.Count}"),
                Is.EqualTo(new[] { "wave_a, 0 1", "wave_a , 1 2" }));
        }

        [Test]
        public void AModelSaysHowMuchItTakesUp()
        {
            byte[] file = Lively().ToFile();

            Assert.That(new MadeUpGame().Read(Lively()).Size, Is.GreaterThan(file.Length / 2));
        }

        private static MadeUpFrame Frame(string name) => new MadeUpFrame(name, (0, 0, 0), (1, 0, 0), (0, 1, 0));

        // Five places in one frame: a square and its middle.
        private static MadeUpModel Square()
        {
            var model = new MadeUpModel();
            model.Frames.Add(new MadeUpFrame("still_a_1", (0, 0, 0), (0, 9, 0), (9, 9, 0), (9, 0, 0), (5, 5, 0)));
            model.Triangles.Add(new[] { 0, 1, 4 });
            return model;
        }

        private static MadeUpModel Lively()
        {
            MadeUpModel model = MadeUpModel.Triangle(Frame("walk_a_01"), Frame("walk_a_02"));
            model.Version = 14;
            model.Surfaces.Add(new MadeUpSurface("hat.bmp").Fan((0, 0, 0), (1, 0, 0), (2, 0, 0)));
            model.Spots.Add(("hand", 0));
            return model;
        }
    }
}
