using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Sections 1 to 3: which place the camera shows, and how far away it looks.</summary>
    public class CameraPlaceTests
    {
        private CameraStage stage;

        [SetUp]
        public void SetUp() => stage = new CameraStage();

        [TearDown]
        public void TearDown() => stage.Dispose();

        [TestCase("photo_left", "12")]
        [TestCase("photo_left; photo_right", "1")]
        [TestCase("photo_right; photo_right", "3")]
        [TestCase("photo_gotoslot 7", "8")]
        [TestCase("photo_gotoslot 99", "12")]
        [TestCase("photo_gotoslot 7; photo_gotoslot -3", "1")]
        public void ThePlacesAreARing(string lines, string place)
        {
            stage.Tell("photo_on; " + lines);
            stage.Frame();
            Assert.That(stage.Place, Is.EqualTo(place));
        }

        [TestCase(0, "1")]
        [TestCase(3, "4")]
        [TestCase(12, "1 filled")]
        public void AtFirstItShowsAnEmptyPlace(int filled, string place)
        {
            for (int index = 0; index < filled; index++)
            {
                stage.Photographs[index] = CameraStage.Photo();
            }

            stage.Tell("photo_on");
            stage.Frame();
            Assert.That(stage.Place, Is.EqualTo(place));
        }

        [Test]
        public void AfterThatItShowsThePlaceWhereItWas()
        {
            stage.Tell("photo_on; photo_gotoslot 5; photo_off; photo_on");
            stage.Frame();
            Assert.That(stage.Place, Is.EqualTo("6"));

            stage.Tell("photo_off");
            stage.Leave();
            stage.Story = new Story();
            stage.Photographs[5] = CameraStage.Photo();
            stage.Enter();
            stage.Tell("photo_on");
            stage.Frame();
            Assert.That(stage.Place, Is.EqualTo("6 filled"));
        }

        [Test]
        public void TheAngleGoesFromTwentyToNinety()
        {
            stage.Tell("photo_on; +photo_zoom_in");
            stage.Frames(20, 0.05f);
            Assert.That(stage.Lens.Angle, Is.EqualTo(60f).Within(0.01f));

            stage.Frames(40, 0.05f);
            Assert.That(stage.Lens.Angle, Is.EqualTo(20f));

            stage.Tell("+photo_zoom_out");
            stage.Frames(10, 0.1f);
            Assert.That(stage.Lens.Angle, Is.EqualTo(50f).Within(0.01f));

            stage.Frames(20, 0.1f);
            Assert.That(stage.Lens.Angle, Is.EqualTo(90f));
        }

        [TestCase("-photo_zoom_in")]
        [TestCase("-photo_zoom_out")]
        public void EitherLineEndsIt(string line)
        {
            stage.Tell("photo_on; +photo_zoom_in");
            stage.Frame(0.1f);
            stage.Tell(line);
            stage.Frame(0.1f);
            Assert.That(stage.Lens.Angle, Is.EqualTo(87f).Within(0.001f));
        }

        [Test]
        public void TheAngleStaysWhileTheGameStandsStill()
        {
            stage.Tell("photo_on; +photo_zoom_in");
            stage.Frame(0.1f, isStill: true);
            Assert.That(stage.Lens.Angle, Is.EqualTo(90f));
        }
    }
}
