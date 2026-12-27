using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>
    /// Scroll bars with pictures of their own. That of a box here goes from 50 to 110, that of a list from 50 to 95.
    /// </summary>
    public sealed class BarLookTests
    {
        private const float ON_BAR = 170f;

        private BoardStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new BoardStage();
            stage.Board.Bars = BoardStage.Look();
        }

        [Test]
        public void TheTrackIsTheLeftSideOfAFrame()
        {
            stage.Box(20);
            Painted painted = stage.Frame();
            Assert.That(painted.Things, Is.EqualTo(new[]
            {
                "frame.tga 148 50 164 66", "frame.tga 148 66 164 82", "frame.tga 148 82 164 98",
                "frame.tga 148 98 164 109", "slide.tga 164 64 180 80", "up.tga 164 50 180 66",
                "down.tga 164 93 180 109",
            }));
            Assert.That(
                painted.Cutouts.Where(one => stage.Shelf.NameOf(one.Picture) == "bars/frame.tga").Select(Painted.Part),
                Is.EqualTo(new[] { "0 16 16 32", "0 16 16 32", "0 16 16 32", "0 16 16 27" }));
        }

        [Test]
        public void ArrowsAndSliderHaveThreeLooksAndTwo()
        {
            TextBox box = stage.Box(20);
            Assert.That(Names(stage.Point(ON_BAR, 55f)), Is.EqualTo("slide uplit down"));
            Assert.That(Names(stage.Down(ON_BAR, 55f)), Is.EqualTo("slide uppressed down"));
            stage.Up();
            Assert.That(Names(stage.Point(ON_BAR, 100f)), Is.EqualTo("slide up downlit"));
            Assert.That(Names(stage.Down(ON_BAR, 100f)), Is.EqualTo("slide up downpressed"));
            stage.Up();
            box.Top = 0;
            Assert.That(Names(stage.Point(ON_BAR, 70f)), Is.EqualTo("slidelit up down"));
            stage.Down(ON_BAR, 70f);
            Assert.That(Names(stage.Point(150f, 70f)), Is.EqualTo("slidelit up down"));
        }

        [Test]
        public void AListHasTheSameBar()
        {
            stage.Pick(9);
            Assert.That(stage.Frame().Things, Is.EqualTo(new[]
            {
                "frame.tga 148 50 164 66", "frame.tga 148 66 164 82", "frame.tga 148 82 164 94",
                "slide.tga 164 64 180 80", "up.tga 164 50 180 66", "down.tga 164 78 180 94",
            }));
        }

        [Test]
        public void TheTrackOfAListWithAFrameIsOfThatFrame()
        {
            stage.ListBox(9).Frame = "game/frame.tga";
            Painted painted = stage.Frame();
            string[] pictures = painted.Cutouts.Where(one => one.Picture != null)
                .Select(one => stage.Shelf.NameOf(one.Picture)).ToArray();
            Assert.That(pictures, Has.Member("game/frame.tga").And.No.Member("bars/frame.tga"));
            Assert.That(painted.Things, Has.Member("frame.tga 148 82 164 94"));
        }

        [Test]
        public void TheLookCanChangeAndGo()
        {
            stage.Box(20).HasSlider = false;
            Assert.That(Names(stage.Frame()), Is.EqualTo("up down"));
            stage.Board.Bars = null;
            Assert.That(Names(stage.Frame()), Is.EqualTo("upbtn downbtn"));
            Assert.That(stage.Paint().Boxes, Has.Length.EqualTo(5));
        }

        private static string Names(Painted painted) => string.Join(
            " ", painted.Things.Where(one => !one.StartsWith("box") && !one.StartsWith("frame"))
                .Select(one => one.Substring(0, one.IndexOf('.'))));
    }
}
