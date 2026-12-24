using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Overdue.Pictures;
using static Overdue.Tests.MadeUpPictures;

namespace Overdue.Tests
{
    /// <summary>Names, the kinds of files, what is missing, and writing: sections 1 to 4 of the spec.</summary>
    public sealed class StillPictureTests
    {
        private MadeUpFiles files;
        private MadeUpTables tables;
        private IPictures pictures;

        [SetUp]
        public void Make()
        {
            files = new MadeUpFiles();
            tables = new MadeUpTables();
            pictures = PicturesUnderTest.Create(files, tables);
        }

        // ---- Names

        [TestCase("textures/wall")]
        [TestCase("textures/wall.tga")]
        [TestCase("textures/wall.bmp")]
        [TestCase("/textures\\WALL.PCX")]
        public void AnEndingInANameDoesNotMatter(string name)
        {
            files.All["textures/wall.png"] = Png(1, 1, GREY, new byte[] { 9 });

            Assert.That(pictures.Read(name).Pixels, Is.EqualTo(new byte[] { 9, 9, 9, 255 }));
        }

        [Test]
        public void TheKindsAreTriedInTheirOrder()
        {
            files.All["a.atd"] = Text("ATD1\ntype=whitenoise\nwidth=2");
            Assert.That(pictures.Read("a").Movement, Is.Not.Null);
            files.All["a.bmp"] = Bmp(1, 1, null, 4, 4, 4, 0);
            Assert.That(pictures.Read("a").Pixels[0], Is.EqualTo(4));
            files.All["a.png"] = Png(1, 1, GREY, new byte[] { 3 });
            Assert.That(pictures.Read("a").Pixels[0], Is.EqualTo(3));
            files.All["a.pcx"] = Pcx(1, 1, new byte[] { 0 }, new byte[] { 2, 2, 2 });
            Assert.That(pictures.Read("a").Pixels[0], Is.EqualTo(2));
            files.All["a.tga"] = Tga(2, 1, 1, 24, 1, 1, 1);
            Assert.That(pictures.Read("a").Pixels[0], Is.EqualTo(1));
        }

        [TestCase("none")]
        [TestCase("")]
        [TestCase(".tga")]
        [TestCase("a.b")]
        public void NoFileIsNull(string name) => Assert.That(pictures.Read(name), Is.Null);

        [Test]
        public void AFileThatTheCallerHasIsReadWithoutLookingForOthers()
        {
            files.All["font.tga"] = Tga(2, 1, 1, 24, 1, 1, 1);
            byte[] font = Pcx(2, 1, new byte[] { 1, 0 }, new byte[] { 9, 8, 7, 1, 2, 3 });

            Assert.That(pictures.Decode("font.pcx", font).Numbers, Is.EqualTo(new byte[] { 1, 0 }));
            Assert.That(pictures.Decode("C:\\photos\\1.TGA", files.All["font.tga"]).Pixels[0], Is.EqualTo(1));
            Assert.That(pictures.Decode("a.tga", Bmp(1, 1, null, 1, 2, 3, 0)).Pixels[0], Is.EqualTo(3));
            Assert.That(pictures.Decode("a.atd", Text("ATD1\ntype=whitenoise\nwidth=2")).Width, Is.EqualTo(2));
            Assert.Throws<InvalidDataException>(() => pictures.Decode("font.pcx", font.Take(50).ToArray()));
        }

        // ---- Kinds

        [Test]
        public void ATgaOf24BitsHasNoAlphaAndItsBottomRowFirst()
        {
            files.All["a.tga"] = Tga(2, 2, 2, 24, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12);

            Picture picture = pictures.Read("a");
            Assert.That((picture.Width, picture.Height), Is.EqualTo((2, 2)));
            Assert.That(picture.Pixels,
                Is.EqualTo(new byte[] { 9, 8, 7, 255, 12, 11, 10, 255, 3, 2, 1, 255, 6, 5, 4, 255 }));
            Assert.That(picture.HasAlpha, Is.False);
            Assert.That(picture.Numbers, Is.Null);
            Assert.That(picture.Movement, Is.Null);
        }

        [Test]
        public void ATgaCanBePackedInRuns()
        {
            // Two times one pixel, then two pixels. Runs go on from row to row.
            files.All["a.tga"] = Tga(10, 1, 4, 32, 0x81, 1, 2, 3, 0, 0x01, 4, 5, 6, 255, 7, 8, 9, 100);
            files.All["b.tga"] = Tga(10, 3, 1, 24, 0x82, 1, 2, 3);

            Assert.That(pictures.Read("a").Pixels,
                Is.EqualTo(new byte[] { 9, 8, 7, 100, 6, 5, 4, 255, 3, 2, 1, 0, 3, 2, 1, 0 }));
            Assert.That(pictures.Read("a").HasAlpha, Is.True);
            Assert.That(pictures.Read("b").Pixels, Is.EqualTo(Repeat(3, 3, 2, 1, 255)));
            Assert.That(pictures.Read("b").HasAlpha, Is.False);
        }

        [TestCase(255, 255, false)]
        [TestCase(0, 1, false)]
        [TestCase(0, 0, true)]
        public void APictureWithNothingToSeeIsInvisible(int first, int second, bool isInvisible)
        {
            files.All["a.tga"] = Tga(2, 2, 1, 32, 1, 2, 3, first, 4, 5, 6, second);

            Assert.That(pictures.Read("a").HasAlpha, Is.True);
            Assert.That(pictures.Read("a").IsInvisible, Is.EqualTo(isInvisible));
        }

        [TestCase(GREY, 1)]
        [TestCase(GREY_ALPHA, 2)]
        [TestCase(COLOR, 3)]
        [TestCase(COLOR_ALPHA, 4)]
        public void APngCanBeGreyOrColouredWithAndWithoutAlpha(int kind, int channels)
        {
            const int width = 5;
            const int height = 7;
            byte[] samples = Enumerable.Range(0, width * height * channels)
                .Select(index => (byte)(index * 37 % 251)).ToArray();
            // Each row has another filter.
            files.All["a.png"] = Png(width, height, kind, samples, filterOf: row => (row + 1) % 5);

            byte[] expected = Enumerable.Range(0, width * height).SelectMany(pixel =>
            {
                byte At(int channel) => samples[pixel * channels + channel];
                return channels < 3
                    ? new[] { At(0), At(0), At(0), channels == 2 ? At(1) : (byte)255 }
                    : new[] { At(0), At(1), At(2), channels == 4 ? At(3) : (byte)255 };
            }).ToArray();
            Picture picture = pictures.Read("a");
            Assert.That((picture.Width, picture.Height), Is.EqualTo((width, height)));
            Assert.That(picture.Pixels, Is.EqualTo(expected));
            Assert.That(picture.HasAlpha, Is.EqualTo(channels == 2 || channels == 4));
            Assert.That(picture.Numbers, Is.Null);
        }

        [Test]
        public void APaletteGivesColoursAndTheirNumbers()
        {
            byte[] palette = { 9, 8, 7, 1, 2, 3 };
            files.All["png.png"] = Png(2, 1, PALETTE, new byte[] { 1, 0 }, palette);
            files.All["pcx.pcx"] = Pcx(2, 1, new byte[] { 1, 0 }, palette);
            files.All["bmp.bmp"] = Bmp(2, 1, new byte[] { 7, 8, 9, 0, 3, 2, 1, 0 }, 1, 0, 0, 0);

            foreach (string name in new[] { "png", "pcx", "bmp" })
            {
                Picture picture = pictures.Read(name);
                Assert.That(picture.Pixels, Is.EqualTo(new byte[] { 1, 2, 3, 255, 9, 8, 7, 255 }), name);
                Assert.That(picture.Numbers, Is.EqualTo(new byte[] { 1, 0 }), name);
                Assert.That(picture.HasAlpha, Is.False, name);
            }
        }

        [Test]
        public void ABmpHasItsBottomRowFirstAndRowsOfFourBytes()
        {
            files.All["a.bmp"] = Bmp(1, 2, null, 1, 2, 3, 99, 4, 5, 6, 99);
            Assert.That(pictures.Read("a").Pixels, Is.EqualTo(new byte[] { 6, 5, 4, 255, 3, 2, 1, 255 }));
            Assert.That(pictures.Read("a").Numbers, Is.Null);

            files.All["b.bmp"] = Bmp(3, 2, new byte[] { 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 2, 0 }, 0, 1, 2, 99, 2, 1, 1, 99);
            Assert.That(pictures.Read("b").Numbers, Is.EqualTo(new byte[] { 2, 1, 1, 0, 1, 2 }));
        }

        [Test]
        public void ANumberBeyondThePaletteIsBlack()
        {
            files.All["a.bmp"] = Bmp(2, 1, new byte[] { 7, 8, 9, 0 }, 0, 1, 0, 0);

            Assert.That(pictures.Read("a").Pixels, Is.EqualTo(new byte[] { 9, 8, 7, 255, 0, 0, 0, 255 }));
            Assert.That(pictures.Read("a").Numbers, Is.EqualTo(new byte[] { 0, 1 }));
        }

        [Test]
        public void APcxCanHavePaddedRowsAndHighNumbers()
        {
            byte[] palette = Enumerable.Range(0, 256)
                .SelectMany(number => new[] { (byte)number, (byte)1, (byte)2 }).ToArray();
            byte[] numbers = Enumerable.Repeat((byte)5, 70).Concat(new byte[] { 200, 255, 192, 191 }).ToArray();
            files.All["a.pcx"] = Pcx(37, 2, numbers, palette, padding: 1);

            Picture picture = pictures.Read("a");
            Assert.That(picture.Numbers, Is.EqualTo(numbers));
            Assert.That(picture.Pixels.Skip(70 * 4).Take(4), Is.EqualTo(new byte[] { 200, 1, 2, 255 }));
        }

        [Test]
        public void AJpgCanBePlain() => CheckJpg(MadeUpJpgs.Plain);

        [Test]
        public void AJpgCanBeProgressive() => CheckJpg(MadeUpJpgs.Progressive);

        [Test]
        public void AJpgCanHaveRestartMarks() => CheckJpg(MadeUpJpgs.Restarting);

        [TestCase("a.tga")]
        [TestCase("a.pcx")]
        [TestCase("a.png")]
        [TestCase("a.jpg")]
        public void TheContentSaysWhatAFileIsAndNotItsEnding(string name)
        {
            files.All[name] = Bmp(1, 1, null, 1, 2, 3, 0);
            Assert.That(pictures.Read("a").Pixels, Is.EqualTo(new byte[] { 3, 2, 1, 255 }));

            files.All[name] = Png(1, 1, GREY, new byte[] { 7 });
            Assert.That(pictures.Read("a").Pixels, Is.EqualTo(new byte[] { 7, 7, 7, 255 }));
        }

        [Test]
        public void AJpgIsToldByItsContentAndGoesBeforeAMovingPicture()
        {
            files.All["a.atd"] = Text("ATD1\ntype=whitenoise\nwidth=2");
            files.All["a.jpg"] = MadeUpJpgs.Plain;
            files.All["b.tga"] = files.All["a.jpg"];
            files.All["c.jpg"] = files.All["a.atd"];
            Assert.That(pictures.Read("a").Width, Is.EqualTo(20));
            Assert.That(pictures.Read("b").Width, Is.EqualTo(20));
            Assert.That(pictures.Read("c").Width, Is.EqualTo(2));

            files.All["a.bmp"] = Bmp(1, 1, null, 4, 4, 4, 0);
            Assert.That(pictures.Read("a").Width, Is.EqualTo(1));
        }

        [Test]
        public void ManyThreadsMayReadAtOnce()
        {
            for (int number = 0; number < 50; number++)
            {
                files.All[$"{number}.png"] = Png(16, 16, GREY, Repeat(256, number), filterOf: row => row % 5);
            }

            files.All["moving.atd"] = Text(
                "ATD1\ntype=animation\ncolortype=1\nwidth=16\nheight=16\n!bitmap\nfile=7\n!frame\nbitmap=0\n");
            Parallel.For(0, 1000, index =>
            {
                Assert.That(pictures.Read($"{index % 50}").Pixels[1000], Is.EqualTo(index % 50));
                Assert.That(pictures.Read("moving").Pixels[1000], Is.EqualTo(7));
            });
        }

        // ---- Missing and broken

        [Test]
        public void EveryFileThatIsCutOffOrChangedIsBrokenOrAPictureButNothingElse()
        {
            byte[] palette = { 9, 8, 7, 1, 2, 3 };
            (string Name, byte[] File)[] whole =
            {
                ("a.tga", Tga(2, 2, 2, 24, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12)),
                ("a.tga", Tga(10, 4, 1, 32, 0x81, 1, 2, 3, 0, 0x01, 4, 5, 6, 255, 7, 8, 9, 100)),
                ("a.png", Png(2, 2, COLOR, Repeat(4, 1, 2, 3), filterOf: row => row)),
                ("a.png", Png(2, 1, PALETTE, new byte[] { 1, 0 }, palette)),
                ("a.bmp", Bmp(2, 1, new byte[] { 7, 8, 9, 0, 3, 2, 1, 0 }, 1, 0, 0, 0)),
                ("a.pcx", Pcx(2, 1, new byte[] { 1, 0 }, palette)),
                ("a.jpg", MadeUpJpgs.Plain),
                ("a.jpg", MadeUpJpgs.Progressive),
            };
            foreach ((string name, byte[] file) in whole)
            {
                files.All.Clear();
                for (int length = 0; length < file.Length; length += 1 + file.Length / 200)
                {
                    files.All[name] = file.Take(length).ToArray();
                    TryRead(name);
                }

                for (int at = 0; at < file.Length; at += 1 + file.Length / 300)
                {
                    foreach (byte value in new byte[] { 0, 1, 0x7F, 0xFF })
                    {
                        files.All[name] = (byte[])file.Clone();
                        files.All[name][at] = value;
                        TryRead(name);
                    }
                }
            }
        }

        [Test]
        public void PixelsThatAreMissingMakeAFileBroken()
        {
            files.All["a.tga"] = Tga(2, 2, 2, 24, 1, 2, 3);
            files.All["b.tga"] = Tga(10, 4, 1, 24, 0x81, 1, 2, 3);
            files.All["c.bmp"] = Bmp(2, 2, null, 1, 2, 3, 4, 5, 6, 0, 0);
            files.All["d.png"] = Png(2, 2, GREY, new byte[4]).Take(60).ToArray();
            files.All["e.jpg"] = MadeUpJpgs.Plain.Take(300).ToArray();

            foreach (string name in new[] { "a", "b", "c", "d", "e" })
            {
                Assert.Throws<InvalidDataException>(() => pictures.Read(name), name);
            }
        }

        [Test]
        public void OtherKindsAreBrokenToo()
        {
            files.All["palette.tga"] = Tga(9, 1, 1, 8, 0, 1, 2, 3);
            files.All["palette.tga"][1] = 1;
            files.All["grey.tga"] = Tga(3, 1, 1, 8, 5);
            files.All["planes.pcx"] = Pcx(1, 1, new byte[] { 0 }, new byte[3]);
            files.All["planes.pcx"][65] = 3;
            files.All["words.png"] = Text("no picture at all, but a text that is long enough for a header of any kind");
            files.All["empty.tga"] = new byte[0];
            files.All["wide.tga"] = Tga(2, 5000, 5000, 24, 1, 2, 3);

            foreach (string name in files.All.Keys.ToArray())
            {
                Assert.Throws<InvalidDataException>(() => pictures.Read(name), name);
            }
        }

        [Test]
        public void TheMissingPictureIsATableOfTheInstalledCopy()
        {
            byte[] table = Enumerable.Range(0, 768).Select(index => (byte)(index % 253)).ToArray();
            tables.All["MissingPicture"] = table;

            Picture missing = PicturesUnderTest.Create(files, tables).Missing;
            Assert.That((missing.Width, missing.Height, missing.HasAlpha), Is.EqualTo((16, 16, false)));
            Assert.That(missing.Pixels.Where((_, index) => index % 4 != 3), Is.EqualTo(table));
            Assert.That(missing.Pixels.Where((_, index) => index % 4 == 3), Is.All.EqualTo(255));
        }

        [TestCase(0)]
        [TestCase(700)]
        public void WithoutTheTableTheMissingPictureHasSquares(int length)
        {
            tables.All["MissingPicture"] = new byte[length];

            IPictures some = PicturesUnderTest.Create(files, tables);
            Assert.That((some.Missing.Width, some.Missing.Height), Is.EqualTo((16, 16)));
            Assert.That(some.Missing, Is.SameAs(some.Missing));
            byte[] At(int x, int y) => some.Missing.Pixels.Skip((y * 16 + x) * 4).Take(4).ToArray();
            byte[] magenta = { 255, 0, 255, 255 };
            byte[] black = { 0, 0, 0, 255 };
            Assert.That(At(0, 0), Is.EqualTo(magenta));
            Assert.That(At(3, 3), Is.EqualTo(magenta));
            Assert.That(At(4, 3), Is.EqualTo(black));
            Assert.That(At(3, 4), Is.EqualTo(black));
            Assert.That(At(15, 15), Is.EqualTo(magenta));
        }

        // ---- Writing

        [Test]
        public void APictureIsWrittenAsAPlainTga()
        {
            var picture = new Picture(300, 1, Repeat(300, 1, 2, 3, 4), true);
            int[] colours = Repeat(300, 3, 2, 1).Select(value => (int)value).ToArray();
            Assert.That(pictures.Write(picture), Is.EqualTo(Tga(2, 300, 1, 24, colours)));

            picture = new Picture(1, 2, new byte[] { 1, 2, 3, 255, 4, 5, 6, 255 }, false);
            files.All["a.tga"] = pictures.Write(picture);
            Assert.That(files.All["a.tga"].Skip(18), Is.EqualTo(new byte[] { 6, 5, 4, 3, 2, 1 }));
            Assert.That(pictures.Read("a").Pixels, Is.EqualTo(picture.Pixels));
        }

        // ---- Helpers

        private void CheckJpg(byte[] file)
        {
            files.All["a.jpg"] = file;
            Picture picture = pictures.Read("a");
            Assert.That((picture.Width, picture.Height, picture.HasAlpha), Is.EqualTo((20, 12, false)));
            for (int y = 0; y < 12; y++)
            {
                for (int x = 0; x < 20; x++)
                {
                    int at = (y * 20 + x) * Picture.PIXEL_SIZE;
                    Assert.That(picture.Pixels[at], Is.EqualTo(40 + 8 * x).Within(6));
                    Assert.That(picture.Pixels[at + 1], Is.EqualTo(200 - 9 * y).Within(6));
                    Assert.That(picture.Pixels[at + 2], Is.EqualTo(60 + 4 * x + 3 * y).Within(6));
                    Assert.That(picture.Pixels[at + 3], Is.EqualTo(255));
                }
            }
        }

        private void TryRead(string name)
        {
            try
            {
                Assert.That(pictures.Read(name), Is.Not.Null);
            }
            catch (InvalidDataException)
            {
            }
        }
    }
}
