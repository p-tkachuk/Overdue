using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What a wide window shows on the left and right of the camera, which is ours.</summary>
    public class CameraSidesTests
    {
        private CameraStage stage;

        [SetUp]
        public void SetUp() => stage = new CameraStage();

        [TearDown]
        public void TearDown() => stage.Dispose();

        [Test]
        public void NothingLiesBesideTheCameraWhenNobodyHasChosenIt()
        {
            stage.Tell("photo_on");
            stage.Frame();
            Assert.That(stage.IsSeen, Is.True);
            Assert.That(stage.Cutouts.Count(one => one.IsFree), Is.EqualTo(0));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ItsFrameCoversAllOnBothSidesOnce(bool isFilled)
        {
            Show(isFilled);
            foreach (float across in new[] { -5000f, -500f, -108f, -106f, -1f, 641f, 746f, 748f, 1140f, 5640f })
            {
                foreach (float down in new[] { 1f, 255f, 257f, 479f })
                {
                    Assert.That(Beside(across, down), Has.Length.EqualTo(1), $"at {across} {down}");
                }
            }
        }

        [Test]
        public void NothingOfThatLiesOnTheGamesScreenOrAboveOrBelow()
        {
            Show();
            foreach (float across in new[] { 1f, 320f, 639f, -50f, 690f })
            {
                foreach (float down in new[] { -1f, 481f })
                {
                    Assert.That(Beside(across, down), Is.Empty, $"at {across} {down}");
                }
            }

            Assert.That(Beside(1f, 240f), Is.Empty);
            Assert.That(Beside(639f, 240f), Is.Empty);
        }

        [TestCase(-50f, 100f, "camera_1b 0 0", 10f, 0f)]
        [TestCase(-300f, 300f, "camera_4b 0 256", 10f, 256f)]
        [TestCase(690f, 100f, "camera_3b 512 0", 117f, 0f)]
        [TestCase(940f, 300f, "camera_6b 512 256", 117f, 256f)]
        public void ItIsOneColumnOfThePictureBesideIt(float across, float down, string picture, float column, float top)
        {
            Show();
            Cutout one = Beside(across, down).Single();
            Assert.That(stage.Screen[stage.Cutouts.IndexOf(one)], Is.EqualTo(picture));
            Assert.That((one.PartFrom.X, one.PartTo.X), Is.EqualTo((column, column + 1)));

            // Each row goes on just where it ends in the picture.
            Assert.That((one.PartFrom.Y, one.First.Place.Y), Is.EqualTo((0f, top)));
            Assert.That(one.PartTo.Y - one.PartFrom.Y, Is.EqualTo(one.Third.Place.Y - one.First.Place.Y));
        }

        [TestCase(-1f)]
        [TestCase(641f)]
        public void ItIsAsLightAsTheCameraBesideItAndDarkerFartherOff(float beside)
        {
            Show();
            Cutout near = Beside(beside, 100f).Single();
            Cutout far = Beside(beside < 0f ? -1000f : 1640f, 100f).Single();
            Assert.That(near.First.Color, Is.EqualTo(Vector4.One));
            Assert.That(near.Second.Color.X, Is.LessThan(0.6f));
            Assert.That(far.First.Color, Is.EqualTo(near.Second.Color));
            Assert.That(far.Second.Color, Is.EqualTo(far.First.Color));
            Assert.That(far.Second.Color.W, Is.EqualTo(1f), "Nothing of the level is seen through it.");
        }

        [Test]
        public void NothingOfItIsInAPhotograph()
        {
            Show();
            stage.Tell("photo_snapshot");
            stage.Frame();
            Assert.That(stage.Cutouts, Is.Empty);
        }

        private void Show(bool isFilled = false)
        {
            stage.Choices.HasSmoothPictures = true;
            stage.Photographs[0] = isFilled ? CameraStage.Photo() : null;
            stage.Tell("photo_on; photo_gotoslot 0");
            stage.Frame();
        }

        // What there is at a place, of all that can be seen beyond the game's screen.
        private Cutout[] Beside(float across, float down) => stage.Cutouts.Where(one => one.IsFree
            && (across - one.First.Place.X) * (across - one.Third.Place.X) < 0f
            && (down - one.First.Place.Y) * (down - one.Third.Place.Y) < 0f).ToArray();
    }
}
