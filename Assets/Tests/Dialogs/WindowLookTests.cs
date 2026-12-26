using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Dialogs;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What a window is made of and where it stands: its box, pictures, frame and single lines.</summary>
    public sealed class WindowLookTests
    {
        private WindowStage stage;

        [SetUp]
        public void SetUp() => stage = new WindowStage();

        [Test]
        public void AWindowWithoutAPlaceStandsAboveTheMiddle()
        {
            stage.Add(1, "Hello");

            Painted painted = stage.Frame();

            Assert.That(painted.Things, Is.EqualTo(new[] { "box 160 24 480 144" }));
            Assert.That(painted.Rows, Is.EqualTo(new[] { "176,40 Hello" }));
        }

        [Test]
        public void AWindowIsInTheMiddleByItsWidth()
        {
            stage.Add(1, "Hello").Width = 201;

            Assert.That(stage.Frame().Things, Is.EqualTo(new[] { "box 220 24 421 144" }));
        }

        [Test]
        public void AWindowStandsWhereItsPageSays()
        {
            At(stage.Add(1, "Hello"), 30, 40, 200, 50);

            Painted painted = stage.Frame();

            Assert.That(painted.Things, Is.EqualTo(new[] { "box 30 40 230 90" }));
            Assert.That(painted.Rows, Is.EqualTo(new[] { "46,56 Hello" }));
        }

        [Test]
        public void AWindowGrowsWithItsText()
        {
            // Twelve lines of 10, and 16 above and below.
            stage.Add(1, string.Join("\n", Enumerable.Repeat("a", 12)));

            Assert.That(stage.Frame().Things, Is.EqualTo(new[] { "box 160 24 480 176" }));
        }

        [Test]
        public void ABoxShadesBetweenTheColoursOfItsCorners()
        {
            stage.Add(1).Colors = new uint[] { 0x80402010, 0xFF0000FF, 0x0100FF00, 0xFFFFFFFF };

            Cutout box = stage.Frame().Cutouts[0];

            Assert.That(box.Picture, Is.Null);
            Assert.That(Bytes(box.First), Is.EqualTo(new Vector4(0x10, 0x20, 0x40, 0x80)));
            Assert.That(Bytes(box.Second), Is.EqualTo(new Vector4(0xFF, 0, 0, 0xFF)));
            Assert.That(Bytes(box.Third), Is.EqualTo(new Vector4(0, 0xFF, 0, 1)));
            Assert.That(Bytes(box.Fourth), Is.EqualTo(new Vector4(0xFF)));
        }

        [Test]
        public void ACornerWithoutAColourHasTheUsualOne()
        {
            stage.Add(1);
            stage.Add(2).Colors = new uint[] { 0, 0xFF0000FF, 0, 0 };

            Painted painted = stage.Frame();

            Cutout usual = painted.Cutouts[0], mixed = painted.Cutouts[1];
            Assert.That(Bytes(usual.First), Is.EqualTo(new Vector4(40, 51, 209, 186)));
            Assert.That(Bytes(usual.Second), Is.EqualTo(new Vector4(25, 43, 86, 124)));
            Assert.That(Bytes(usual.Third), Is.EqualTo(new Vector4(0, 0, 76, 142)));
            Assert.That(Bytes(usual.Fourth), Is.EqualTo(new Vector4(0, 0, 0, 137)));
            Assert.That(mixed.First.Color, Is.EqualTo(usual.First.Color));
            Assert.That(Bytes(mixed.Second), Is.EqualTo(new Vector4(0xFF, 0, 0, 0xFF)));
            Assert.That(mixed.Third.Color, Is.EqualTo(usual.Third.Color));
            Assert.That(mixed.Fourth.Color, Is.EqualTo(usual.Fourth.Color));
        }

        [Test]
        public void AWindowCanBeWithoutABoxAndKeepsItsFrame()
        {
            WindowPage page = stage.Add(1, "Hello");
            page.Traits = WindowTraits.NoBox;
            page.Style = WindowStage.FRAME;

            Assert.That(stage.Frame().Order, Is.EqualTo("text wood.pcx"));
        }

        [Test]
        public void PicturesStandInTheWindowInTheirOwnOrTheirGivenSize()
        {
            stage.Shelf.Add("gameflow/bob.pcx", 40, 30);
            stage.Shelf.Add("gameflow/some/ann.pcx", 10, 10);
            At(stage.Add(1), 100, 200, 300, 150).Pictures = new[]
            {
                new PagePicture("bob.pcx", 5, 6, null, null, false),
                new PagePicture("some/ann.pcx", -7, 8, 20, 25, false),
            };

            Assert.That(stage.Frame().Things, Is.EqualTo(new[]
            {
                "box 100 200 400 350", "bob.pcx 105 206 145 236", "ann.pcx 93 208 113 233",
            }));
        }

        [Test]
        public void ANameCanClimbOutOfTheFolderOfTheDialogs()
        {
            stage.Shelf.Add("signs/arrow.pcx", 10, 10);
            stage.Add(1).Pictures = new[] { new PagePicture("../signs/arrow.pcx", 0, 0, null, null, false) };

            Assert.That(stage.Frame().Things, Has.Member("arrow.pcx 160 24 170 34"));
        }

        [Test]
        public void APictureBehindStandsForTheBox()
        {
            stage.Shelf.Add("gameflow/wall.pcx", 40, 30);
            stage.Shelf.Add("gameflow/bob.pcx", 40, 30);
            stage.Shelf.Add("gameflow/other.pcx", 40, 30);
            At(stage.Add(1, "Hello"), 100, 200, 300, 150).Pictures = new[]
            {
                new PagePicture("bob.pcx", 0, 0, null, null, false), new PagePicture("wall.pcx", 5, 6, 7, 8, true),
                new PagePicture("other.pcx", 0, 0, null, null, true),
            };

            Painted painted = stage.Frame();

            Assert.That(painted.Things, Is.EqualTo(new[] { "wall.pcx 105 206 405 356", "bob.pcx 100 200 140 230" }));
            Assert.That(painted.Order, Is.EqualTo("wall.pcx bob.pcx text"));
        }

        [Test]
        public void APictureBehindThatIsMissingLeavesTheBoxOutToo()
        {
            stage.Add(1, "Hello").Pictures = new[] { new PagePicture("nowhere.pcx", 0, 0, null, null, true) };

            Assert.That(stage.Frame().Order, Is.EqualTo("text"));
        }

        [Test]
        public void TheFrameLiesOverTheTextAndUnderTheSingleLines()
        {
            stage.Shelf.Add("gameflow/bob.pcx", 40, 30);
            WindowPage page = At(stage.Add(1, "Hello"), 100, 200, 32, 32);
            page.Style = WindowStage.FRAME;
            page.Pictures = new[] { new PagePicture("bob.pcx", 0, 0, null, null, false) };
            page.Prints = new[] { new PagePrint("There", 1, 2, 1f, 1f, 1f, 1f, string.Empty) };

            Painted painted = stage.Frame();

            Assert.That(painted.Order, Is.EqualTo("box bob.pcx text wood.pcx text"));
            Assert.That(painted.Things.Count(one => one.StartsWith("wood")), Is.EqualTo(12));
            Assert.That(painted.Things, Has.Member("wood.pcx 84 184 100 200").And.Member("wood.pcx 132 232 148 248"));
        }

        [Test]
        public void AWindowThatNamesNoFrameHasTheUsualOne()
        {
            stage.Shelf.Add("graphics/interface/windows/default_style.pcx", 64, 64);
            stage.Add(1, "Hello").Style = string.Empty;

            Assert.That(stage.Frame().Order, Is.EqualTo("box text default_style.pcx"));
        }

        [TestCase("wood.pcx")]
        [TestCase("wood.PCX")]
        public void AStyleCanHaveItsEndingAlready(string style)
        {
            stage.Add(1, "Hello").Style = style;

            Assert.That(stage.Frame().Order, Is.EqualTo("box text wood.pcx"));
        }

        [TestCase("null")]
        [TestCase("NULL")]
        [TestCase("nowhere")]
        public void AWindowCanBeWithoutAFrame(string style)
        {
            stage.Shelf.Add("graphics/interface/windows/null.pcx", 64, 64);
            stage.Add(1, "Hello").Style = style;

            Assert.That(stage.Frame().Order, Is.EqualTo("box text"));
        }

        [Test]
        public void SingleLinesStandWhereTheySay()
        {
            stage.Shelf.AddFont("thick", 11, 12);
            stage.Shelf.AddFont("prochars", 9, 9);
            At(stage.Add(1), 100, 200, 60, 60).Prints = new[]
            {
                new PagePrint("one two three", 10, 20, 0.25f, 2f, -1f, 0.5f, string.Empty),
                new PagePrint("ab", 0, 30, 1f, 1f, 1f, 3f, "thick"),
                new PagePrint("cd", 0, 40, 1f, 1f, 1f, 1f, "nowhere"),
            };

            Painted painted = stage.Frame();

            Assert.That(painted.Rows, Is.EqualTo(new[] { "110,220 onetwothree", "100,230 ab", "100,240 cd" }));
            Assert.That(painted.Letter('o').First.Color, Is.EqualTo(new Vector4(0.25f, 1f, 0f, 0.5f)));
            Assert.That(painted.Letter('a').First.Color, Is.EqualTo(Vector4.One));
            Assert.That(painted.Letter('b').First.Place.X, Is.EqualTo(112f), "in its own font");
            Assert.That(painted.Letter('d').First.Place.X, Is.EqualTo(106f), "in that of the window");
            Assert.That(painted.Letter('w').First.Place.X, Is.EqualTo(142f), "a space goes eight on");
        }

        [TestCase(0f, 0f, 0f)]
        [TestCase(0f, 0.5f, -0.5f)]
        public void ASingleLineWithoutAnyColourIsWhite(float red, float green, float blue)
        {
            stage.Add(1).Prints = new[] { new PagePrint("a", 0, 0, red, green, blue, 0.5f, string.Empty) };

            Assert.That(stage.Frame().Letter('a').First.Color, Is.EqualTo(new Vector4(1f, 1f, 1f, 0.5f)));
        }

        private static WindowPage At(WindowPage page, int left, int top, int width, int height)
        {
            (page.Left, page.Top, page.Width, page.Height) = (left, top, width, height);
            return page;
        }

        // The colour in the numbers that a file has.
        private static Vector4 Bytes(CutoutCorner corner)
        {
            Vector4 all = corner.Color * 255f;
            return new Vector4(Round(all.X), Round(all.Y), Round(all.Z), Round(all.W));
        }

        private static float Round(float number) => (float)System.Math.Round(number, 3);
    }
}
