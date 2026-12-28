using NUnit.Framework;
using Overdue.Play;

namespace Overdue.Tests
{
    /// <summary>How fast the game's time runs, by the lines of scripts and of the key for it.</summary>
    public sealed class TimeLineTests
    {
        private const float FRAME = 0.01f;

        private Parts parts;
        private Game game;

        [SetUp]
        public void MakeGame()
        {
            parts = MadeUpParts.Of(new MadeUpFiles(), _ => { });
            game = new Game(parts, null);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ALineHasTheTimeRunSlowerUntilAnotherOne()
        {
            Assert.That(After("timescale .5"), Is.EqualTo(0.5f * FRAME).Within(1e-6f));
            Assert.That(After("timescale"), Is.EqualTo(0.5f * FRAME).Within(1e-6f), "a line that says nothing");
            Assert.That(game.Clock.RealSeconds, Is.EqualTo(FRAME), "the time of the menus");
            Assert.That(After("timescale 1"), Is.EqualTo(FRAME).Within(1e-6f));
        }

        [Test]
        public void TheLineOfTheKeyHasARateOfItsOwn()
        {
            After("timescale .5");
            Assert.That(After("timescale 8 *"), Is.EqualTo(4f * FRAME).Within(1e-6f));
            Assert.That(After("timescale 0 *"), Is.EqualTo(0.5f * FRAME).Within(1e-6f));
            Assert.That(After("timescale 0"), Is.EqualTo(FRAME).Within(1e-6f));
        }

        // The game's time in the frame behind the one in which the line runs.
        private float After(string line)
        {
            parts.Console.Add(line);
            game.Frame(new FrameInput(FRAME));
            game.Frame(new FrameInput(FRAME));
            return game.Clock.Seconds;
        }
    }
}
