using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>Section 6: what lies over the level.</summary>
    public class CameraScreenTests
    {
        private CameraStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new CameraStage();
            // To the time 0.4: the mark is lit, and the number is seen by 1 - ((1 + cos(1.6 pi)) / 2)^2.
            Pass(0.4f);
        }

        [TearDown]
        public void TearDown() => stage.Dispose();

        [Test]
        public void AnEmptyPlaceIsSeenThroughACrosshair()
        {
            stage.Photographs[1] = CameraStage.Photo();
            stage.Tell("photo_on");
            stage.Frame(0f);

            var wanted = new List<string>
            {
                "camera_1b 0 0", "camera_2b 256 0", "camera_3b 512 0", "camera_4b 0 256", "camera_5b 256 256",
                "camera_6b 512 256", "crosshair 312 232", "slot_empty 384 452", "slot_highlight 384 452",
                "_bigfont 32 32 1: 0 1 0 0.57", "slot_filled 400 452",
            };
            wanted.AddRange(Enumerable.Range(2, 10).Select(place => $"slot_empty {384 + 16 * place} 452"));
            wanted.AddRange(new[]
            {
                "zoom_in 620 224", "zoom_out 620 272", "prev_pic 224 456", "next_pic 320 456", "snapshot 272 456",
                "anox7 32 440 hint",
            });
            Assert.That(stage.Screen, Is.EquivalentTo(wanted));
            Assert.That(InOrder(
                "camera_5b 256 256", "crosshair 312 232", "slot_empty 384 452", "slot_highlight 384 452"));
        }

        [Test]
        public void AFilledPlaceShowsItsPhotograph()
        {
            stage.Photographs[0] = CameraStage.Photo();
            stage.Tell("photo_on; photo_gotoslot 0; +photo_help");
            stage.Frame(0f);

            var wanted = new List<string>
            {
                "camera_1a 0 0", "camera_2a 256 0", "camera_3a 512 0", "camera_4a 0 256", "camera_5a 256 256",
                "camera_6a 512 256", "photograph 192 144 448 336", "slot_filled 384 452", "slot_highlight 384 452",
                "_bigfont 202 154 1: 1 0 0 0.57",
            };
            wanted.AddRange(Enumerable.Range(1, 11).Select(place => $"slot_empty {384 + 16 * place} 452"));
            wanted.AddRange(new[]
            {
                "zoom_in 620 224", "zoom_out 620 272", "prev_pic 224 456", "next_pic 320 456", "delete 272 456",
                "photo_key 26 376",
            });
            Assert.That(stage.Screen, Is.EquivalentTo(wanted));
            Assert.That(InOrder("camera_5a 256 256", "photograph 192 144 448 336", "_bigfont 202 154 1: 1 0 0 0.57"));
        }

        [TestCase(0.01f, true)]
        [TestCase(0.11f, false)]
        [TestCase(0.39f, false)]
        [TestCase(0.41f, true)]
        [TestCase(0.59f, true)]
        public void TheMarkIsLitInTheEndOfEachHalfSecond(float later, bool isLit)
        {
            stage.Tell("photo_on");
            Pass(later);
            Assert.That(stage.Screen.Contains("slot_highlight 384 452"), Is.EqualTo(isLit));
        }

        [Test]
        public void TheScreenStandsStillWithTheTimeOfTheGame()
        {
            stage.Tell("photo_on");
            stage.Frame(0f);
            string[] before = stage.Screen;
            stage.Frame(0.3f, isStill: true);
            Assert.That(stage.Screen, Is.EqualTo(before));
        }

        [Test]
        public void TheMarkIsLitForAWhileWhenItHasMoved()
        {
            stage.Tell("photo_on");
            Pass(0.15f);
            stage.Tell("photo_right");
            Pass(0.2f);
            Assert.That(stage.Screen, Does.Contain("slot_highlight 400 452"), "at 0.75, 0.2 after it has moved");

            stage.Tell("photo_right");
            Pass(0.29f);
            Pass(0.02f);
            Assert.That(stage.Screen, Does.Not.Contain("slot_highlight 416 452"), "at 1.06, 0.31 after it has moved");
        }

        [TestCase(0.1f, "0")]
        [TestCase(0.35f, "1")]
        [TestCase(0.475f, "0.75")]
        public void TheNumberComesAndGoesTwiceInASecond(float later, string alpha)
        {
            stage.Tell("photo_on");
            Pass(later);
            string number = stage.Screen.Single(one => one.StartsWith("_bigfont")).Split(' ').Last();
            Assert.That(number, Is.EqualTo(alpha));
        }

        [Test]
        public void NothingIsSeenOfItWhileItIsAwayAndBetweenLevels()
        {
            Assert.That(stage.IsSeen, Is.False);

            stage.Tell("photo_on");
            stage.Leave();
            stage.Frame();
            Assert.That(stage.IsSeen, Is.False);
        }

        // The game's time goes on by a tenth of a second in a frame at most.
        private void Pass(float seconds)
        {
            for (; seconds > 0.1f; seconds -= 0.1f)
            {
                stage.Frame(0.1f);
            }

            stage.Frame(seconds);
        }

        private bool InOrder(params string[] things)
        {
            int[] places = things.Select(thing => System.Array.IndexOf(stage.Screen, thing)).ToArray();
            return places.SequenceEqual(places.OrderBy(place => place)) && !places.Contains(-1);
        }
    }
}
