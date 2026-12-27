using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The ride of a bar to the head of its page (section 3).</summary>
    public sealed class BarRideTests
    {
        [TestCase("universe", 17)]
        [TestCase("options", 18)]
        [TestCase("mods", 19)]
        [TestCase("credits", 20)]
        public void EachPageHasItsWay(string word, int steps)
        {
            var stage = new MenuStage();
            stage.Line("mainmenu " + word);

            stage.Frames(steps - 1);
            Assert.That(stage.Log.Last(), Is.EqualTo("show users 0"));
            stage.Frames(1);

            Assert.That(stage.Log.Last(), Does.StartWith("show"));
            Assert.That(stage.Log.Last(), Does.Not.Contain("users"));
        }

        [TestCase(0, 58, 59)]
        [TestCase(1, 74, 59)]
        [TestCase(6, 154, 59)]
        [TestCase(7, 160, 59)]
        [TestCase(8, 160, 43)]
        [TestCase(11, 160, 3)]
        [TestCase(12, 176, 3)]
        [TestCase(17, 250, 3)]
        [TestCase(18, 234, 3)]
        [TestCase(22, 170, 3)]
        [TestCase(23, 160, 3)]
        [TestCase(24, 160, 19)]
        [TestCase(27, 160, 59)]
        [TestCase(28, 144, 59)]
        [TestCase(33, 64, 59)]
        [TestCase(34, 58, 59)]
        public void TheBarGoesInStepsOfSixteenOutAndBack(int steps, int x, int y)
        {
            var stage = new MenuStage();
            stage.Line("mainmenu");

            stage.Frames(System.Math.Min(steps, 17));
            if (steps > 17)
            {
                stage.Press("PGDN");
                stage.Frames(steps - 17);
            }

            PushButton bar = stage.Bar("one");
            Assert.That(new[] { bar.X, bar.Y }, Is.EqualTo(new[] { x, y }));
        }

        [Test]
        public void AStepWaitsForAHundredthOfASecondAndDropsTheRest()
        {
            var stage = new MenuStage();
            stage.Line("mainmenu");
            PushButton bar = stage.Bar("one");

            stage.Frames(1, 1f / 128f);
            Assert.That(bar.X, Is.EqualTo(58));
            stage.Frames(1, 1f / 128f);
            Assert.That(bar.X, Is.EqualTo(74));
            stage.Frames(1, 1f / 128f);
            Assert.That(bar.X, Is.EqualTo(74));
            stage.Frames(1, 1f);
            Assert.That(bar.X, Is.EqualTo(90));
        }

        [Test]
        public void AClickOnABarDoesNothingMeanwhile()
        {
            var stage = new MenuStage();
            stage.Line("mainmenu");
            stage.Frames(2);
            stage.Log.Clear();

            stage.Click(stage.Bar("three"));
            stage.Arrive();

            Assert.That(stage.Log, Is.EqualTo(new[] { "sound movesel3", "show one 0" }));
        }

        [Test]
        public void TheWayIsPaintedAsFarAsItIsRidden()
        {
            var stage = new MenuStage();
            stage.Line("mainmenu");

            stage.Frames(2);
            Assert.That(Way(stage), Is.EqualTo(new[] { "fs_dothor 58,66 cut 16,16", "fs_dothor 74,66 cut 16,16" }));

            stage.Frames(7);
            Assert.That(Way(stage), Is.EqualTo(new[]
            {
                "fs_dothor 58,66 cut 16,16", "fs_dothor 74,66 cut 16,16", "fs_dothor 90,66 cut 16,16",
                "fs_dothor 106,66 cut 16,16", "fs_dothor 122,66 cut 16,16", "fs_dothor 138,66 cut 16,16",
                "fs_dothor 154,66 cut 6,16", "fs_dotvert 160,34 cut 16,16", "fs_dotvert 160,50 cut 16,16",
                "fs_nub 158,64",
            }));

            stage.Frames(3);
            Assert.That(Way(stage).Skip(7), Is.EqualTo(new[]
            {
                "fs_dotvert 160,10 cut 16,16", "fs_dotvert 160,26 cut 16,16", "fs_dotvert 160,42 cut 16,16",
                "fs_dotvert 160,58 cut 16,8", "fs_nub 158,64", "fs_dothor 160,10 cut 16,16", "fs_nub 158,8",
            }));
        }

        [Test]
        public void TheWayBackIsStillPainted()
        {
            var stage = MenuStage.Shown();
            Assert.That(Way(stage), Has.Length.EqualTo(19));

            stage.Press("PGDN");
            stage.Frames(16);

            Assert.That(Way(stage), Is.EqualTo(new[] { "fs_dothor 58,66 cut 6,16" }));
        }

        private static string[] Way(MenuStage stage) =>
            stage.Paint().Where(one => one.StartsWith("fs_dot") || one.StartsWith("fs_nub")).ToArray();
    }
}
