using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Pictures;
using static Overdue.Tests.MadeUpPictures;

namespace Overdue.Tests
{
    /// <summary>The text of a moving picture, and animations: sections 5 and 6 of the spec.</summary>
    public sealed class AnimationTests
    {
        private const string HEAD = "ATD1\ntype=animation\ncolortype=3\n";
        private const string DOT = "width=1\nheight=1\n";

        private MadeUpFiles files;
        private IPictures pictures;

        // One pixel each, whose red tells which it is: 10, 20, 30 and 40.
        [SetUp]
        public void Make()
        {
            files = new MadeUpFiles();
            pictures = PicturesUnderTest.Create(files, new MadeUpTables());
            for (int number = 1; number <= 4; number++)
            {
                files.All[$"dot{number}.png"] = Png(1, 1, COLOR, new byte[] { (byte)(number * 10), 1, 2 });
            }
        }

        // ---- The text

        [Test]
        public void RemarksAndBlanksArePassedOver()
        {
            files.All["a.atd"] = Text(
                "ATD1\r\n# type = whitenoise\r\n\r\n  type\t=  animation   as they say\r\ncolortype = 3\r\n"
                + "width=2\r\nheight = 1\r\n#mood = grim\r\n"
                + "!bitmap\r\nfile = dot1.png\r\n\t\r\n!frame \r\n bitmap = 0\r\n x = 1\r\n");

            Picture picture = pictures.Read("a");
            Assert.That((picture.Width, picture.Height), Is.EqualTo((2, 1)));
            Assert.That(picture.Pixels, Is.EqualTo(new byte[] { 0, 0, 0, 255, 10, 1, 2, 255 }));
        }

        [Test]
        public void WhatTheSpecDoesNotNameIsPassedOver()
        {
            files.All["a.atd"] = Text(
                "ATD1 of ours\ntype=animation\ncolortype=3\nmood=grim\nnothing at all\n// width=5\nheight=1\nwidth=1\n"
                + "!bitmap\nfile=dot1.png\nsize=4\n!frame\nbitmap=0\ncolour=7\n");

            Assert.That(pictures.Read("a").Pixels, Is.EqualTo(new byte[] { 10, 1, 2, 255 }));
        }

        [Test]
        public void OfASettingThatIsThereTwiceTheLastCounts() =>
            Assert.That(
                Read("width=2\nheight=1\nwidth=4\n!bitmap\nfile=dot1\n!frame\nbitmap=0\nx=0\nx=3\n").Pixels[12],
                Is.EqualTo(10));

        [Test]
        public void ASizeThatIsLeftOutIsOne()
        {
            files.All["a.atd"] = Text(HEAD + "!bitmap\nfile=dot1\n!frame\nbitmap=0\n");

            Assert.That((pictures.Read("a").Width, pictures.Read("a").Height), Is.EqualTo((1, 1)));
        }

        [Test]
        public void SettingsThatAreLeftOutHaveTheirUsualValues()
        {
            Picture picture = Read("!bitmap\nfile=dot1\n!frame\nbitmap=0\n");

            Assert.That(picture.HasAlpha, Is.False);
            Assert.That(picture.IsInvisible, Is.False);
            Assert.That(picture.Numbers, Is.Null);
            Assert.That(picture.Movement.IsSmooth, Is.True);
            Assert.That(picture.Movement.IsRepeated, Is.True);
        }

        [Test]
        public void SmoothAndRepeatedAreSettings()
        {
            Picture picture = Read("bilinear=0\nclamp=1\n!bitmap\nfile=dot1\n!frame\nbitmap=0\n");

            Assert.That(picture.Movement.IsSmooth, Is.False);
            Assert.That(picture.Movement.IsRepeated, Is.False);
        }

        [TestCase("dot1")]
        [TestCase("DOT1.bmp")]
        [TestCase("\\dot1.png")]
        public void ABitmapIsLookedForLikeAnyPicture(string name) =>
            Assert.That(Read($"!bitmap\nfile={name}\n!frame\nbitmap=0\n").Pixels[0], Is.EqualTo(10));

        [TestCase(1, GREY, 1, new byte[] { 50, 50, 50, 255 })]
        [TestCase(2, GREY_ALPHA, 2, new byte[] { 50, 50, 50, 51 })]
        [TestCase(3, COLOR, 3, new byte[] { 50, 51, 52, 255 })]
        [TestCase(4, COLOR_ALPHA, 4, new byte[] { 50, 51, 52, 53 })]
        public void ABitmapIsOfTheKindThatIsSaid(int said, int kind, int channels, byte[] expected)
        {
            files.All["one.png"] = Png(1, 1, kind, new byte[] { 50, 51, 52, 53 }.Take(channels).ToArray());
            for (int type = 1; type <= 4; type++)
            {
                files.All["a.atd"] = Text(
                    $"ATD1\ntype=animation\ncolortype={type}\n{DOT}!bitmap\nfile=one\n!frame\nbitmap=0\n");
                if (type != said)
                {
                    Assert.Throws<InvalidDataException>(() => pictures.Read("a"));
                    continue;
                }

                Assert.That(pictures.Read("a").Pixels, Is.EqualTo(expected));
                Assert.That(pictures.Read("a").HasAlpha, Is.EqualTo(channels == 2 || channels == 4));
            }
        }

        [TestCase("ATD1\nwidth=1\nheight=1\ncolortype=3\n!bitmap\nfile=dot1\n!frame\nbitmap=0", TestName = "No type")]
        [TestCase("ATD1\nwidth=1\nheight=1\ntype=film\ncolortype=3\n!bitmap\nfile=dot1\n!frame\nbitmap=0",
            TestName = "Another type")]
        [TestCase("ATD1\nwidth=1\nheight=1\ntype=animation\n!bitmap\nfile=dot1\n!frame\nbitmap=0",
            TestName = "No kind of bitmaps")]
        [TestCase("ATD1\nwidth=1\nheight=1\ntype=animation\ncolortype=5\n!bitmap\nfile=dot1\n!frame\nbitmap=0",
            TestName = "Another kind")]
        [TestCase(HEAD + DOT + "!bitmap\nfile=dot1", TestName = "No frame")]
        [TestCase(HEAD + DOT + "!frame\nbitmap=0", TestName = "No bitmap")]
        [TestCase(HEAD + DOT + "!bitmap\n!frame\nbitmap=0", TestName = "A bitmap without a file")]
        [TestCase(HEAD + DOT + "!bitmap\nfile=dot1\n!frame\nwait=1", TestName = "A frame without a bitmap")]
        [TestCase(HEAD + DOT + "!bitmap\nfile=dot1\n!frame\nbitmap=1", TestName = "A bitmap that is not there")]
        [TestCase(HEAD + DOT + "!bitmap\nfile=dot1\n!frame\nbitmap=0\nnext=1", TestName = "A frame that is not there")]
        [TestCase(HEAD + DOT + "!bitmap\nfile=dot9\n!frame\nbitmap=0", TestName = "A file that is not there")]
        [TestCase(HEAD + DOT + "!bitmap\nfile=broken\n!frame\nbitmap=0", TestName = "A broken file")]
        [TestCase(HEAD + DOT + "!bitmap\nfile=moving\n!frame\nbitmap=0", TestName = "A moving picture in another")]
        [TestCase(HEAD + DOT + "!bitmap\nfile=palette\n!frame\nbitmap=0", TestName = "A bitmap with a palette")]
        [TestCase(HEAD + DOT + "!bitmap\nfile=dot1\n!frame\nbitmap=0\nx=1", TestName = "Outside on the right")]
        [TestCase(HEAD + DOT + "!bitmap\nfile=dot1\n!frame\nbitmap=0\ny=-1", TestName = "Outside at the top")]
        [TestCase(HEAD + "width=9000\nheight=9000\n!bitmap\nfile=dot1\n!frame\nbitmap=0", TestName = "Too large")]
        [TestCase(HEAD + "width=-1\nheight=1\n!bitmap\nfile=dot1\n!frame\nbitmap=0", TestName = "A size below 0")]
        public void WhatCannotBeReadIsBroken(string text)
        {
            files.All["broken.png"] = Text("nothing");
            files.All["palette.png"] = Png(1, 1, PALETTE, new byte[] { 0 }, new byte[] { 1, 2, 3 });
            files.All["moving.atd"] = Text(HEAD + "!bitmap\nfile=dot1\n!frame\nbitmap=0");
            files.All["a.atd"] = Text(text);

            Assert.Throws<InvalidDataException>(() => pictures.Read("a"));
        }

        [Test]
        public void FramesThatTakeNoTimeCannotLeadRoundInACircle()
        {
            Assert.Throws<InvalidDataException>(() => Read(Frames((0, 1, "1"), (1, 2, "-1"), (2, 1, "-1"))));
            Assert.That(Read(Frames((0, 1, "-1"), (1, 2, "0"), (2, 0, "-1"))).Pixels[0], Is.EqualTo(20));
        }

        [Test]
        public void ADamagedTextIsBrokenOrAPictureButNothingElse()
        {
            string whole = HEAD + "width=2\nheight=2\n" + Frames((0, 1, ".1"), (1, 0, "-1")) + "x=1\n";
            for (int at = 0; at < whole.Length; at++)
            {
                foreach (string change in new[] { "", "=", "9", "-", "\n", "\0", "99999999999", "1e99" })
                {
                    files.All["a.atd"] = Text(whole.Substring(0, at) + change + whole.Substring(at + 1));
                    try
                    {
                        IMovingPicture playing = pictures.Read("a").Movement.Start(new Dice(1));
                        playing.Advance(1f);
                    }
                    catch (InvalidDataException)
                    {
                    }
                }
            }
        }

        // ---- What is seen

        [Test]
        public void AFrameReplacesItsPixelsAndLeavesTheOthers()
        {
            files.All["base.png"] = Png(3, 2, COLOR_ALPHA, Repeat(6, 100, 100, 100, 200));
            files.All["eye.png"] = Png(1, 1, COLOR_ALPHA, new byte[] { 7, 8, 9, 0 });
            files.All["a.atd"] = Text(
                "ATD1\ntype=animation\ncolortype=4\nwidth=4\nheight=2\n!bitmap\nfile=base\n!bitmap\nfile=eye\n"
                + "!frame\nbitmap=0\nnext=1\nwait=1\n!frame\nbitmap=1\nx=2\ny=1\n");

            Picture picture = pictures.Read("a");
            byte[] seen = { 100, 100, 100, 200 };
            byte[] clear = { 0, 0, 0, 0 };
            byte[][] expected = { seen, seen, seen, clear, seen, seen, seen, clear };
            Assert.That(picture.Pixels, Is.EqualTo(expected.SelectMany(pixel => pixel)));

            IMovingPicture playing = picture.Movement.Start(new Dice(1));
            Assert.That(playing.Pixels, Is.EqualTo(picture.Pixels));
            Play(playing, 1.1f);
            expected[6] = new byte[] { 7, 8, 9, 0 };
            Assert.That(playing.Pixels, Is.EqualTo(expected.SelectMany(pixel => pixel)));
            Assert.That(picture.Pixels[6 * 4], Is.EqualTo(100), "The picture itself never changes.");
        }

        [Test]
        public void AFrameThatTakesNoTimeIsSeenWithTheNext()
        {
            files.All["pair.png"] = Png(2, 1, COLOR, new byte[] { 90, 0, 0, 91, 0, 0 });
            Picture picture = Read(
                "width=2\nheight=1\n!bitmap\nfile=pair\n!bitmap\nfile=dot1\n!bitmap\nfile=dot2\n"
                + "!frame\nbitmap=0\nwait=-1\nnext=1\n!frame\nbitmap=1\nx=1\nwait=.5\nnext=2\n"
                + "!frame\nbitmap=0\nwait=-1\nnext=3\n!frame\nbitmap=2\n");
            IMovingPicture playing = picture.Movement.Start(new Dice(1));

            Assert.That(picture.Pixels, Is.EqualTo(new byte[] { 90, 0, 0, 255, 10, 1, 2, 255 }));
            Play(playing, 0.45f);
            Assert.That(playing.Pixels, Is.EqualTo(picture.Pixels));
            Play(playing, 0.15f);
            Assert.That(playing.Pixels, Is.EqualTo(new byte[] { 20, 1, 2, 255, 91, 0, 0, 255 }));
        }

        // ---- When

        // The frames change at 0.117, 0.333 and 0.65 seconds.
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        [TestCase(1000)]
        public void AFrameIsSeenForItsWaitAndASixtiethMore(int rate)
        {
            IMovingPicture playing = Start(Frames((0, 1, ".1"), (1, 2, "0.2"), (2, 3, ".3"), (3, -1, "0")));

            var changes = new List<(byte Red, float Time)>();
            for (int step = 1; step <= rate * 2; step++)
            {
                byte before = playing.Pixels[0];
                bool mayHaveChanged = playing.Advance(1f / rate);
                Assert.That(mayHaveChanged, Is.EqualTo(playing.Pixels[0] != before));
                if (playing.Pixels[0] != before)
                {
                    changes.Add((playing.Pixels[0], step / (float)rate));
                }
            }

            Assert.That(changes.Select(change => change.Red), Is.EqualTo(new[] { 20, 30, 40 }));
            float[] expected = { 0.117f, 0.333f, 0.65f };
            for (int index = 0; index < expected.Length; index++)
            {
                Assert.That(
                    changes[index].Time, Is.InRange(expected[index] - 0.018f, expected[index] + 1f / rate + 0.018f));
            }
        }

        [TestCase(20)]
        [TestCase(60)]
        [TestCase(144)]
        public void AnAnimationIsAsFastAtAnyRate(int rate)
        {
            // Two frames of 0.05 seconds each: 10 rounds take one second.
            IMovingPicture playing = Start(Frames((0, 1, "0.0333333"), (1, 0, "0.0333333")));
            Play(playing, 30.025f, rate);
            Assert.That(playing.Pixels[0], Is.EqualTo(10));
            Play(playing, 0.05f, rate);
            Assert.That(playing.Pixels[0], Is.EqualTo(20));
        }

        [TestCase(20)]
        [TestCase(60)]
        [TestCase(144)]
        public void FramesWithoutAWaitFollowSixtyTimesASecond(int rate)
        {
            IMovingPicture playing = Start(Frames((0, 1, "0"), (1, 2, "0"), (2, 3, "0"), (3, 0, "0")));
            var seen = new List<byte>();
            for (int step = 0; step < 100; step++)
            {
                // 6.5 of a sixtieth of a second, 26.5, 46.5 and so on.
                Play(playing, step == 0 ? 6.5f / 60f : 1f / 3f, rate);
                seen.Add(playing.Pixels[0]);
            }

            Assert.That(seen.Count(red => red == 30), Is.GreaterThan(95));
        }

        [Test]
        public void MoreThanASecondCountsAsOne()
        {
            string frames = Frames((0, 1, "0.45"), (1, 2, "0.45"), (2, 3, "0.45"), (3, -1, "0.45"));
            IMovingPicture playing = Start(frames);
            playing.Advance(1000f);
            Assert.That(playing.Pixels[0], Is.EqualTo(30));
            playing.Advance(1f);
            Assert.That(playing.Pixels[0], Is.EqualTo(40));
        }

        [TestCase("")]
        [TestCase("wait=.1\nnext=-1\n")]
        public void WithoutANextItStays(string end)
        {
            IMovingPicture playing = Start(Frames((0, 1, "0.1")) + "!frame\nbitmap=1\n" + end);
            Play(playing, 1f);
            Assert.That(playing.Pixels[0], Is.EqualTo(20));
            Assert.That(Play(playing, 5f), Is.False);
            Assert.That(playing.Pixels[0], Is.EqualTo(20));
        }

        [Test]
        public void EachThatIsStartedPlaysForItself()
        {
            Picture picture = Read(Frames((0, 1, "0.1"), (1, 0, "0.1")));
            IMovingPicture one = picture.Movement.Start(new Dice(1));
            Play(one, 0.15f);
            IMovingPicture other = picture.Movement.Start(new Dice(1));

            Assert.That(one.Pixels[0], Is.EqualTo(20));
            Assert.That(other.Pixels[0], Is.EqualTo(10));
            Assert.That(one.Pixels, Is.SameAs(one.Pixels));
        }

        // ---- Going to a frame

        [Test]
        public void AFrameCanBeGoneToAtOnce()
        {
            IMovingPicture playing = Start(Frames((0, 0, "5"), (1, 1, "5"), (2, 3, "0.3"), (3, 0, "0.3")));
            Play(playing, 0.1f);

            Assert.That(playing.GoTo(2), Is.True);
            Assert.That(playing.Pixels[0], Is.EqualTo(30));
            Play(playing, 0.25f);
            Assert.That(playing.Pixels[0], Is.EqualTo(30));
            Play(playing, 0.15f);
            Assert.That(playing.Pixels[0], Is.EqualTo(40));
        }

        [Test]
        public void GoingToAFrameWakesOneThatHasEnded()
        {
            IMovingPicture playing = Start(Frames((0, -1, "0"), (1, 2, "0.1"), (2, -1, "0")));
            Play(playing, 1f);

            playing.GoTo(1);
            Assert.That(playing.Pixels[0], Is.EqualTo(20));
            Play(playing, 0.2f);
            Assert.That(playing.Pixels[0], Is.EqualTo(30));
        }

        [Test]
        public void AFrameThatTakesNoTimeIsGoneToWithTheNext()
        {
            IMovingPicture playing = Start(Frames((0, 0, "5"), (1, 2, "-1"), (2, 0, "5")));

            playing.GoTo(1);
            Assert.That(playing.Pixels[0], Is.EqualTo(30));
        }

        [TestCase(-1)]
        [TestCase(2)]
        public void AFrameThatIsNotThereIsNotGoneTo(int frame)
        {
            IMovingPicture playing = Start(Frames((0, 1, "0.3"), (1, 0, "0.3")));
            Play(playing, 0.2f);

            Assert.That(playing.GoTo(frame), Is.False);
            Play(playing, 0.05f);
            Assert.That(playing.Pixels[0], Is.EqualTo(10));
            Play(playing, 0.1f);
            Assert.That(playing.Pixels[0], Is.EqualTo(20));
        }

        // ---- Helpers

        private Picture Read(string text)
        {
            files.All["a.atd"] = Text(HEAD + (text.StartsWith("width") ? text : DOT + text));
            return pictures.Read("a");
        }

        private IMovingPicture Start(string text) => Read(text).Movement.Start(new Dice(1));

        // The four dots, and frames of them.
        private static string Frames(params (int Bitmap, int Next, string Wait)[] frames) =>
            string.Concat(Enumerable.Range(1, 4).Select(number => $"!bitmap\nfile=dot{number}.png\n"))
            + string.Concat(frames.Select(
                frame => $"!frame\nbitmap={frame.Bitmap}\nnext={frame.Next}\nwait={frame.Wait}\n"));

        // Whether it said that anything may have changed.
        private static bool Play(IMovingPicture playing, float seconds, int rate = 60)
        {
            bool hasChanged = false;
            float left = seconds;
            for (; left > 1f / rate; left -= 1f / rate)
            {
                hasChanged |= playing.Advance(1f / rate);
            }

            return playing.Advance(left) | hasChanged;
        }
    }
}
