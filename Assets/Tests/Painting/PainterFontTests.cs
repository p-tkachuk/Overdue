using System.Numerics;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Fonts: what of a picture counts, how wide and high letters are, and texts in one line.</summary>
    public sealed class PainterFontTests
    {
        private PictureShelf shelf;
        private IPainter painter;

        [SetUp]
        public void SetUp()
        {
            shelf = new PictureShelf();
            painter = PaintingUnderTest.Painter(shelf, new Dice(1));
        }

        [Test]
        public void ALetterGoesOneFurtherThanItsLastColumn()
        {
            shelf.AddFont("some", letter => (letter == 'i' ? 2 : 9, 8));

            Assert.That(painter.Font("some").Width("i"), Is.EqualTo(3));
            Assert.That(painter.Font("some").Width("mimi"), Is.EqualTo(26));
        }

        [Test]
        public void ALetterIsAsWideAsItsLastColumnWhereverItBegins()
        {
            shelf.AddSheet("some", (letter, x, y) => x == 11 && y == 3 ? PictureShelf.WHITE : PictureShelf.NOTHING);

            Assert.That(painter.Font("some").Width("a"), Is.EqualTo(13));
        }

        [Test]
        public void ALetterWithoutInkIsSevenWide()
        {
            shelf.AddFont("some", letter => letter == 'a' ? (5, 8) : (0, 0));

            Assert.That(painter.Font("some").Width("b"), Is.EqualTo(8));
        }

        [TestCase(' ')]
        [TestCase((char)160)]
        public void ASpaceIsSevenWideWhateverItsCellHas(char space)
        {
            shelf.AddFont("some", letter => (12, 8));

            Assert.That(painter.Font("some").Width($"{space}"), Is.EqualTo(8));
        }

        [Test]
        public void BlackCountsInAPlainFont()
        {
            AddShadowed("some");

            Assert.That(painter.Font("some").Width("a"), Is.EqualTo(10));
            Assert.That(painter.Font("some").Height, Is.EqualTo(12));
        }

        [Test]
        public void BlackDoesNotCountInAFontWithALineBeforeItsName()
        {
            AddShadowed("_some");

            Assert.That(painter.Font("_some").Width("a"), Is.EqualTo(7));
            Assert.That(painter.Font("_some").Height, Is.EqualTo(11));
        }

        [Test]
        public void TheHeightIsThatOfTheLowestLetter()
        {
            shelf.AddFont("some", letter => (5, letter == 'g' ? 13 : 9));

            Assert.That(painter.Font("some").Height, Is.EqualTo(13));
        }

        [Test]
        public void MarksBeforeTheSpaceDoNotMakeALineHigher()
        {
            shelf.AddFont("some", letter => (5, letter <= ' ' ? 16 : 9));

            Assert.That(painter.Font("some").Height, Is.EqualTo(9));
        }

        [Test]
        public void ALineIsAtLeastFourHigh()
        {
            shelf.AddFont("some", 5, 2);

            Assert.That(painter.Font("some").Height, Is.EqualTo(4));
        }

        [Test]
        public void AFontWithoutAPaletteGoesByAlpha()
        {
            var pixels = new byte[PictureShelf.SHEET * PictureShelf.SHEET * Picture.PIXEL_SIZE];
            // The fourth column of the letter "0", which begins 48 rows down.
            pixels[((48 * PictureShelf.SHEET) + 3) * Picture.PIXEL_SIZE + 3] = 20;
            shelf.Set("graphics/fonts/some.pcx", new Picture(PictureShelf.SHEET, PictureShelf.SHEET, pixels, true));

            Assert.That(painter.Font("some").Width("0"), Is.EqualTo(5));
        }

        [Test]
        public void ThereIsNoFontWithoutAPictureOfItsSize()
        {
            shelf.AddSheet("short", (letter, x, y) => PictureShelf.WHITE, 128);

            Assert.That(painter.Font("short"), Is.Null);
            Assert.That(painter.Font("nowhere"), Is.Null);
        }

        [Test]
        public void TheCaseOfANameDoesNotCount()
        {
            shelf.AddFont("Some", 5, 9);

            Assert.That(painter.Font("sOME"), Is.Not.Null);
        }

        [Test]
        public void ALineWritesEachLetterFromItsCell()
        {
            Picture sheet = shelf.AddFont("some", 5, 9);
            var painted = new Painted(shelf);

            int width = painter.Font("some").Line(painted.Cutouts, "aB", 30, 40, new Vector4(0.1f, 0.2f, 0.3f, 0.4f));

            Assert.That(width, Is.EqualTo(12));
            Cutout first = painted.Letter('a'), second = painted.Letter('B');
            Assert.That(Painted.Place(first), Is.EqualTo("30 40 46 56"));
            Assert.That(Painted.Part(first), Is.EqualTo("16 96 32 112"));
            Assert.That(Painted.Place(second), Is.EqualTo("36 40 52 56"));
            Assert.That(Painted.Part(second), Is.EqualTo("32 64 48 80"));
            Assert.That(first.Picture, Is.SameAs(sheet));
            foreach (CutoutCorner corner in new[] { first.First, first.Second, first.Third, first.Fourth })
            {
                Assert.That(corner.Color, Is.EqualTo(new Vector4(0.1f, 0.2f, 0.3f, 0.4f)));
            }
        }

        [Test]
        public void ASpaceInALineGoesEightOn()
        {
            shelf.AddFont("some", 5, 9);
            var painted = new Painted(shelf);

            int width = painter.Font("some").Line(painted.Cutouts, "a b", 0, 0, Vector4.One);

            Assert.That(painted.Lefts, Is.EqualTo(new[] { 0f, 14f }));
            Assert.That(width, Is.EqualTo(20));
        }

        [Test]
        public void ALineBreakInALineIsALetter()
        {
            shelf.AddFont("some", letter => (letter == '\n' ? 7 : 5, 9));
            var painted = new Painted(shelf);

            painter.Font("some").Line(painted.Cutouts, "a\nb", 0, 0, Vector4.One);

            Assert.That(painted.Rows, Is.EqualTo(new[] { "0,0 a\nb" }));
            Assert.That(painted.Lefts, Is.EqualTo(new[] { 0f, 6f, 14f }));
        }

        [Test]
        public void ACharacterThatNoFontHasIsAQuestionMark()
        {
            shelf.AddFont("some", letter => (letter == '?' ? 4 : 5, 9));
            var painted = new Painted(shelf);

            int width = painter.Font("some").Line(painted.Cutouts, "\u0416\u00ff", 0, 0, Vector4.One);

            Assert.That(painted.Rows, Is.EqualTo(new[] { "0,0 ?\u00ff" }));
            Assert.That(width, Is.EqualTo(11));
        }

        // White to the sixth column and the eleventh row, with a black shadow to the ninth and the twelfth.
        private void AddShadowed(string name) => shelf.AddSheet(name, (letter, x, y) =>
            letter <= ' ' ? PictureShelf.NOTHING
            : x < 6 && y < 11 ? PictureShelf.WHITE
            : x < 9 && y < 12 ? PictureShelf.BLACK
            : PictureShelf.NOTHING);
    }
}
