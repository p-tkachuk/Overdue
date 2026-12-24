using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Pictures;
using static Overdue.Tests.MadeUpPictures;

namespace Overdue.Tests
{
    /// <summary>Two layers that move through each other, and noise: sections 7 and 8 of the spec.</summary>
    public sealed class LayerTests
    {
        private const string NAMES =
            "ATD1\ntype=interform\nmother=mother.png\nfather=father.png\npalette=palette.png\n";

        private MadeUpFiles files;
        private IPictures pictures;

        // The palette's red is the number of the colour. The father is black, so half the mother is seen.
        [SetUp]
        public void Make()
        {
            files = new MadeUpFiles();
            pictures = PicturesUnderTest.Create(files, new MadeUpTables());
            files.All["palette.png"] = Png(256, 2, COLOR, Enumerable.Range(0, 512)
                .SelectMany(number => new[] { (byte)(number < 256 ? number : 99), (byte)5, (byte)6 }).ToArray());
            files.All["father.png"] = Png(16, 16, GREY, new byte[256]);
        }

        // ---- Colours

        [Test]
        public void TheTwoLayersAreHalvedAndLookedUpInThePalette()
        {
            files.All["mother.png"] = Png(2, 2, GREY, new byte[] { 0, 10, 255, 255 });
            files.All["father.png"] = Png(2, 2, GREY, new byte[] { 1, 21, 254, 255 });

            Picture picture = Read("width=2\nheight=2\n");
            Assert.That(Reds(picture.Pixels), Is.EqualTo(new[] { 0, 15, 254, 255 }));
            Assert.That(picture.Pixels.Skip(4).Take(4), Is.EqualTo(new byte[] { 15, 5, 6, 255 }));
            Assert.That(picture.Numbers, Is.Null);
            Assert.That(picture.Movement.IsSmooth, Is.True);
            Assert.That(picture.Movement.IsRepeated, Is.True);
        }

        [Test]
        public void OfALayerWithAPaletteTheNumbersCount()
        {
            files.All["mother.png"] = Png(2, 1, PALETTE, new byte[] { 2, 0 }, Repeat(3, 200, 201, 202));

            Assert.That(Reds(Read("width=2\n").Pixels), Is.EqualTo(new[] { 1, 0 }));
        }

        [TestCase(255, false)]
        [TestCase(254, true)]
        public void ItHasAlphaWhenAColourOfTheTopRowIsSeenThrough(int alpha, bool hasAlpha)
        {
            files.All["mother.png"] = Png(1, 1, GREY, new byte[] { 200 });
            byte[] colours = Repeat(512, 1, 2, 3, 255);
            colours[100 * 4 + 3] = (byte)alpha;
            colours[300 * 4 + 3] = 0;
            files.All["palette.png"] = Png(256, 2, COLOR_ALPHA, colours);

            Picture picture = Read("");
            Assert.That(picture.HasAlpha, Is.EqualTo(hasAlpha));
            Assert.That(picture.Pixels, Is.EqualTo(new byte[] { 1, 2, 3, (byte)alpha }));
        }

        [Test]
        public void OfALayerThatIsLargerThanThePictureAPartIsSeen()
        {
            files.All["mother.png"] = Png(2, 2, GREY, new byte[] { 20, 40, 60, 80 });
            Assert.That(Reds(Read("width=1\nheight=2\n").Pixels), Is.EqualTo(new[] { 10, 30 }));
        }

        [Test]
        public void ALayerThatIsSmallerThanThePictureIsRepeated()
        {
            files.All["mother.png"] = Png(2, 2, GREY, new byte[] { 20, 40, 60, 80 });
            Assert.That(Reds(Read("width=4\nheight=4\n").Pixels), Is.EqualTo(new[]
            {
                10, 20, 10, 20, 30, 40, 30, 40, 10, 20, 10, 20, 30, 40, 30, 40,
            }));
        }

        [TestCase("mother.png", TestName = "Without a mother")]
        [TestCase("father.png", TestName = "Without a father")]
        [TestCase("palette.png", TestName = "Without a palette")]
        public void AllThreePicturesHaveToBeThere(string name)
        {
            files.All["mother.png"] = Png(1, 1, GREY, new byte[] { 0 });
            Assert.That(Read(""), Is.Not.Null);
            files.All.Remove(name);
            Assert.Throws<InvalidDataException>(() => Read(""));
            files.All[name] = Text("nothing");
            Assert.Throws<InvalidDataException>(() => Read(""));
            files.All[name] = Png(255, 1, COLOR, Repeat(255, 1, 2, 3));
            Assert.Throws<InvalidDataException>(() => Read(""));

            files.All["a.atd"] = Text(NAMES.Replace(name, string.Empty));
            Assert.Throws<InvalidDataException>(() => pictures.Read("a"));
        }

        [Test]
        public void ThePaletteHasColours()
        {
            files.All["mother.png"] = Png(1, 1, GREY, new byte[] { 0 });
            files.All["palette.png"] = Png(256, 1, GREY, new byte[256]);
            Assert.Throws<InvalidDataException>(() => Read(""));
            files.All["palette.png"] = Png(256, 1, PALETTE, new byte[256], new byte[3]);
            Assert.Throws<InvalidDataException>(() => Read(""));
        }

        // ---- Moving

        // It has moved by a little more than a pixel, and is seen moved by one or two.
        [TestCase("mother_vx=.25", 1, 0)]
        [TestCase("mother_vx=-0.25", -1, 0)]
        [TestCase("mother_vy=0.25", 0, 1)]
        [TestCase("mother_vy=-.25", 0, -1)]
        [TestCase("mother_vx=.25\nmother_vy=-.25", 1, -1)]
        [TestCase("mother_vx=0\nmother_vy=0", 0, 0)]
        public void ALayerScrollsByWholePixels(string speeds, int left, int up)
        {
            files.All["mother.png"] = Png(4, 4, GREY, Enumerable.Range(0, 16).Select(n => (byte)(n * 2)).ToArray());
            Picture picture = Read("width=4\nheight=4\nmother_move=scroll\n" + speeds + "\n");
            Assert.That(Reds(picture.Pixels), Is.EqualTo(Enumerable.Range(0, 16)));

            IMovingPicture playing = picture.Movement.Start(new Dice(1));
            Assert.That(playing.Pixels, Is.EqualTo(picture.Pixels));
            for (int step = 0; step < 65; step++)
            {
                playing.Advance(1f / 60f);
            }

            int[] Moved(int byLeft, int byUp) => Enumerable.Range(0, 16)
                .Select(pixel => (pixel / 4 + byUp + 8) % 4 * 4 + (pixel % 4 + byLeft + 8) % 4).ToArray();
            Assert.That(
                Reds(playing.Pixels),
                Is.EqualTo(Moved(left, up)).Or.EqualTo(Moved(2 * left, up))
                    .Or.EqualTo(Moved(left, 2 * up)).Or.EqualTo(Moved(2 * left, 2 * up)));
        }

        [Test]
        public void BothLayersMoveEachInItsOwnMeasure()
        {
            files.All["mother.png"] = Png(4, 1, GREY, new byte[] { 0, 2, 4, 6 });
            files.All["father.png"] = Png(8, 1, GREY, new byte[] { 0, 20, 40, 60, 80, 100, 120, 140 });
            IMovingPicture playing = Read(
                "width=4\nmother_move=scroll\nfather_move=scroll\nmother_vx=0.5\nfather_vx=0.5\n")
                .Movement.Start(new Dice(1));

            // Mother by 2 and a bit, father by 4 and a bit.
            playing.Advance(1f);
            playing.Advance(0.05f);
            int first = playing.Pixels[0];
            Assert.That(first, Is.EqualTo(40 + 2).Or.EqualTo(40 + 3).Or.EqualTo(50 + 2).Or.EqualTo(50 + 3));
        }

        [Test]
        public void ItSaysWhetherAnythingHasChanged()
        {
            files.All["mother.png"] = Png(4, 1, GREY, new byte[] { 2, 4, 6, 8 });
            IMovingPicture playing = Read("width=4\nmother_move=scroll\nmother_vx=0.25\n").Movement.Start(new Dice(1));

            int changes = 0;
            for (int step = 0; step < 60 * 20 + 30; step++)
            {
                byte before = playing.Pixels[0];
                bool mayHaveChanged = playing.Advance(1f / 60f);
                Assert.That(mayHaveChanged, Is.EqualTo(playing.Pixels[0] != before));
                changes += mayHaveChanged ? 1 : 0;
            }

            // One a second, the first at once or after a second.
            Assert.That(changes, Is.InRange(20, 21));
        }

        [TestCase("")]
        [TestCase("mother_vx=1\nfather_speed=1\n")]
        [TestCase("mother_move=none\nmother_vx=1\n")]
        public void LayersThatDoNotMoveStandStill(string settings)
        {
            files.All["mother.png"] = Png(4, 1, GREY, new byte[] { 2, 4, 6, 8 });
            Picture picture = Read("width=4\n" + settings);
            IMovingPicture playing = picture.Movement.Start(new Dice(1));

            Assert.That(playing.Advance(0.3f) | playing.Advance(0.6f) | playing.GoTo(0), Is.False);
            Assert.That(playing.Pixels, Is.EqualTo(picture.Pixels));
        }

        // ---- Noise

        [Test]
        public void NoiseIsNewEachTime()
        {
            files.All["a.atd"] = Text("ATD1\ntype=whitenoise\nwidth=64\nheight=32\ncolortype=4\n");
            Picture picture = pictures.Read("a");
            Assert.That((picture.Width, picture.Height, picture.HasAlpha), Is.EqualTo((64, 32, true)));
            Assert.That(picture.Movement.IsRepeated, Is.True);

            IMovingPicture playing = picture.Movement.Start(new Dice(1));
            for (int time = 0; time < 5; time++)
            {
                byte[] before = playing.Pixels.ToArray();
                Assert.That(playing.Advance(0.001f), Is.True);
                Assert.That(playing.Pixels.Where((value, index) => value == before[index]).Count(), Is.LessThan(100));
                Assert.That(playing.Pixels.Average(value => value), Is.EqualTo(127.5).Within(8));
                Assert.That(playing.Pixels.Min(), Is.LessThan(5));
                Assert.That(playing.Pixels.Max(), Is.GreaterThan(250));
            }

            Assert.That(playing.GoTo(0), Is.False);
        }

        [TestCase("", false, false)]
        [TestCase("colortype=2\nbilinear=1\n", true, true)]
        public void GreyNoiseHasNoColours(string settings, bool hasAlpha, bool isSmooth)
        {
            files.All["a.atd"] = Text("ATD1\ntype=whitenoise\nwidth=16\nheight=16\n" + settings);
            Picture picture = pictures.Read("a");
            IMovingPicture playing = picture.Movement.Start(new Dice(1));
            playing.Advance(0.01f);

            Assert.That(picture.HasAlpha, Is.EqualTo(hasAlpha));
            Assert.That(picture.Movement.IsSmooth, Is.EqualTo(isSmooth));
            for (int at = 0; at < playing.Pixels.Length; at += Picture.PIXEL_SIZE)
            {
                Assert.That(playing.Pixels[at + 1], Is.EqualTo(playing.Pixels[at]));
                Assert.That(playing.Pixels[at + 2], Is.EqualTo(playing.Pixels[at]));
            }

            int opaque = playing.Pixels.Where((value, index) => index % 4 == 3 && value == 255).Count();
            Assert.That(opaque, hasAlpha ? Is.LessThan(20) : Is.EqualTo(256));
        }

        // ---- Helpers

        private Picture Read(string settings)
        {
            files.All["a.atd"] = Text(NAMES + settings);
            return pictures.Read("a");
        }

        private static int[] Reds(byte[] pixels) =>
            pixels.Where((_, index) => index % Picture.PIXEL_SIZE == 0).Select(value => (int)value).ToArray();
    }
}
