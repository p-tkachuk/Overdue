using System.Linq;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The saves that the program makes by itself, when the player wants them to have all.</summary>
    public sealed class WholeStorySaveTests
    {
        private const string FILE = "save/somebody/newsave3B9ACA00.sav";
        private const string FOLDER = "save/somebody/photos/newsave3B9ACA00/";

        private FlowStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new FlowStage();
            stage.Story.Photographs[1] = new Photograph(FlowPictures.Of(6), new Photographed[0]);
        }

        [TearDown]
        public void TearDown() => stage.Dispose();

        [Test]
        public void TheyHaveWhatIsGoneAndThePhotographs()
        {
            stage.Choices.KeepsAllInAutosaves = true;
            SetOut();

            Assert.That(stage.Saves.KeptGone, Is.True);
            Assert.That(
                stage.Written(), Is.EqualTo(new[] { FILE, FOLDER + "photo02.dat", FOLDER + "photo02.tga" }));
        }

        [Test]
        public void OtherwiseTheyHaveTheStoryAlone()
        {
            SetOut();

            Assert.That(stage.Saves.KeptGone, Is.False);
            Assert.That(stage.Written(), Is.EqualTo(new[] { FILE }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ThePhotographsAreThereAgainWhateverTheChoiceIsNow(bool isStillWanted)
        {
            stage.Choices.KeepsAllInAutosaves = true;
            SetOut();
            stage.Travel();
            stage.Choices.KeepsAllInAutosaves = isStillWanted;
            stage.Story.Photographs[1] = null;

            Assert.That(stage.Flow.Load("newsave3B9ACA00"), Is.True);
            stage.Travel();

            int[] places = Enumerable.Range(0, Photographs.COUNT)
                .Where(place => stage.Story.Photographs[place] != null).ToArray();
            Assert.That(places, Is.EqualTo(new[] { 1 }));
            Assert.That(stage.Story.Photographs[1].Picture.Width, Is.EqualTo(6));
        }

        [Test]
        public void WithoutTheSaveNoPhotographIsWritten()
        {
            stage.Choices.KeepsAllInAutosaves = true;
            stage.Write("save/somebody", new byte[1]);
            SetOut();

            Assert.That(stage.Written(), Is.EqualTo(new[] { "save/somebody" }));
        }

        // The dialogs have named the place that he leaves.
        private void SetOut()
        {
            stage.Settings["storysave"] = "The Yard";
            stage.Line("map hall");
        }
    }
}
