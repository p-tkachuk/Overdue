using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>When the letters are painted from the game's picture, and when from the one that is traced.</summary>
    public sealed class FinerLettersTests
    {
        private const string FONT = "graphics/fonts/some.pcx", LETTERS = "graphics/fonts/conchars.pcx";

        private readonly List<Cutout> painted = new List<Cutout>();
        private PictureShelf shelf;
        private TracedShelf traced;
        private Choices choices;
        private IPainter painter;

        [SetUp]
        public void SetUp()
        {
            painted.Clear();
            shelf = new PictureShelf();
            shelf.AddFont("some", 5, 9);
            traced = new TracedShelf();
            choices = new Choices { HasSmoothPictures = true };
            painter = PaintingUnderTest.Painter(shelf, new Dice(1), traced, choices);
        }

        [Test]
        public void ALetterTakesTheSameRoomFromTheSamePartOfTheFinerPicture()
        {
            traced.All[FONT] = Finer(1024);

            int width = painter.Font("some").Line(painted, "aB", 30, 40, new Vector4(0.1f, 0.2f, 0.3f, 0.4f));

            Assert.That(width, Is.EqualTo(12));
            Assert.That(painted.Select(one => one.Picture), Is.All.SameAs(traced.All[FONT]));
            Assert.That(painted.Select(Painted.Place), Is.EqualTo(new[] { "30 40 46 56", "36 40 52 56" }));
            Assert.That(painted.Select(Painted.Part), Is.EqualTo(new[] { "64 384 128 448", "128 256 192 320" }));
            Assert.That(painted[0].First.Color, Is.EqualTo(new Vector4(0.1f, 0.2f, 0.3f, 0.4f)));
        }

        [Test]
        public void UntilItIsThereTheGamesIsSeenAndNobodyWaits()
        {
            Write();
            Assert.That(painted.Single().Picture, Is.SameAs(shelf[FONT]));
            Assert.That(Painted.Part(painted.Single()), Is.EqualTo("16 96 32 112"));
            Assert.That(traced.Asked, Is.EqualTo(new[] { FONT }));

            traced.All[FONT] = Finer(1024);
            painted.Clear();
            Write();
            Assert.That(painted.Single().Picture, Is.SameAs(traced.All[FONT]));
        }

        [Test]
        public void WhoHasNotChosenItSeesTheGamesAndNothingIsTraced()
        {
            traced.All[FONT] = Finer(1024);
            choices.HasSmoothPictures = false;
            Write();
            Assert.That(painted.Single().Picture, Is.SameAs(shelf[FONT]));
            Assert.That(traced.Asked, Is.Empty);
        }

        [Test]
        public void TheChoiceCountsAtOnceAlsoForAFontThatWasSeen()
        {
            traced.All[FONT] = Finer(1024);
            Write();
            choices.HasSmoothPictures = false;
            Write();
            Assert.That(painted.Select(one => one.Picture), Is.EqualTo(new[] { traced.All[FONT], shelf[FONT] }));
        }

        [Test]
        public void OneThatCannotBeTracedStaysAsItIs()
        {
            traced.All[FONT] = null;
            Write();
            Assert.That(painted.Single().Picture, Is.SameAs(shelf[FONT]));
        }

        [Test]
        public void WhoPaintsPartsOfAPictureOfLettersGetsFinerOnesToo()
        {
            shelf.Add(LETTERS, 128, 128);
            traced.All[LETTERS] = Finer(512);

            bool isThere = painter.Part(painted, LETTERS, new Vector2(10, 20), new Vector2(8, 24), new Vector2(8, 8));

            Assert.That(isThere, Is.True);
            Assert.That(painted.Single().Picture, Is.SameAs(traced.All[LETTERS]));
            Assert.That(Painted.Place(painted.Single()), Is.EqualTo("10 20 18 28"));
            Assert.That(Painted.Part(painted.Single()), Is.EqualTo("32 96 64 128"));
        }

        [Test]
        public void PartsOfOtherPicturesAreNotTraced()
        {
            shelf.Add("graphics/wood.pcx", 32, 32);
            painter.Part(painted, "graphics/wood.pcx", Vector2.Zero, Vector2.Zero, new Vector2(8, 8));
            Assert.That(painted.Single().Picture, Is.SameAs(shelf["graphics/wood.pcx"]));
            Assert.That(traced.Asked, Is.Empty);
        }

        private void Write() => painter.Font("some").Line(painted, "a", 0, 0, Vector4.One);

        private static Picture Finer(int size) =>
            new Picture(size, size, new byte[size * size * Picture.PIXEL_SIZE], true, isTraced: true);

        /// <summary>What has been traced, by its path, and what was asked for ahead.</summary>
        private sealed class TracedShelf : IKept<Picture>
        {
            public Dictionary<string, Picture> All { get; } =
                new Dictionary<string, Picture>(StringComparer.OrdinalIgnoreCase);

            public List<string> Asked { get; } = new List<string>();

            public bool IsReady => true;

            public bool IsRead(string path) => All.ContainsKey(path);

            // To ask for one that is not there would be to wait for it.
            public Picture Get(string path) => All[path];

            public void Ahead(string path) => Asked.Add(path);
        }
    }
}
