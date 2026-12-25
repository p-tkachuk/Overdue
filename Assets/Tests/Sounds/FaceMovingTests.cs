using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>How the channels of a face open and shut.</summary>
    public sealed class FaceMovingTests
    {
        private const float NEARLY = 0.03f;

        private VoiceStage stage;
        private Entity clerk;

        [SetUp]
        public void Begin()
        {
            stage = new VoiceStage();
            clerk = stage.Add("classname", "character_clerk");
        }

        [Test]
        public void AChannelOpensEvenly()
        {
            stage.Faces.Open(clerk, 12, 2f);
            stage.Pass(0.25f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(0.5f).Within(NEARLY));
            stage.Pass(0.3f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(1f));
            stage.Pass(5f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(1f));
            Assert.That(clerk.Look.Face.Sum(), Is.EqualTo(1f), "no other is open");
        }

        [Test]
        public void ItOpensToAShare()
        {
            stage.Faces.Open(clerk, 12, 1f, 0.4f);
            stage.Pass(0.2f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(0.2f).Within(NEARLY));
            stage.Pass(1f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(0.4f).Within(0.0001f));
        }

        [Test]
        public void ItGoesOnFromWhereItIs()
        {
            stage.Faces.Open(clerk, 12, 1f, 0.4f);
            stage.Pass(1f);
            stage.Faces.Open(clerk, 12, 1f, 0.8f);
            stage.Pass(0.2f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(0.6f).Within(NEARLY));
            stage.Pass(1f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(0.8f).Within(0.0001f));
            stage.Faces.Open(clerk, 12, 1f, 0.3f);
            stage.Pass(0.02f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(0.3f).Within(0.0001f), "it was further open");
        }

        [Test]
        public void ItShutsFromAShare()
        {
            stage.Faces.Shut(clerk, 10, 1f, 0.8f);
            stage.Pass(0.02f);
            Assert.That(clerk.Look.Face[10], Is.EqualTo(0.8f).Within(NEARLY));
            stage.Pass(0.4f);
            Assert.That(clerk.Look.Face[10], Is.EqualTo(0.4f).Within(NEARLY));
            stage.Pass(0.5f);
            Assert.That(clerk.Look.Face[10], Is.EqualTo(0f));
            stage.Pass(5f);
            Assert.That(clerk.Look.Face[10], Is.EqualTo(0f));
        }

        [Test]
        public void WithoutARateItStaysAsItWas()
        {
            stage.Faces.Open(clerk, 12, 4f, 0.5f);
            stage.Pass(1f);
            stage.Faces.Shut(clerk, 12, 0f);
            stage.Faces.Shut(clerk, 13, 0f);
            stage.Pass(1f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(clerk.Look.Face[13], Is.EqualTo(0f));
        }

        [Test]
        public void TheOthersOfTheMouthShut()
        {
            stage.Faces.Open(clerk, 2, 10f);
            stage.Faces.Open(clerk, 9, 10f, 0.5f);
            stage.Faces.Open(clerk, 10, 10f);
            stage.Pass(0.5f);
            stage.Faces.Open(clerk, 4, 2f);
            stage.Faces.ShutOthers(clerk, 4, 2f);
            stage.Pass(0.2f);
            Assert.That(clerk.Look.Face[2], Is.EqualTo(0.6f).Within(NEARLY));
            Assert.That(clerk.Look.Face[9], Is.EqualTo(0.1f).Within(NEARLY));
            Assert.That(clerk.Look.Face[4], Is.EqualTo(0.4f).Within(NEARLY));
            Assert.That(clerk.Look.Face[10], Is.EqualTo(1f), "it is none of the mouth");
            stage.Pass(0.5f);
            Assert.That(clerk.Look.Face[2], Is.EqualTo(0f));
            Assert.That(clerk.Look.Face[9], Is.EqualTo(0f));
            Assert.That(clerk.Look.Face[4], Is.EqualTo(1f));
        }

        [Test]
        public void TheOthersOfTheRestShut()
        {
            stage.Faces.Open(clerk, 3, 10f);
            stage.Faces.Open(clerk, 10, 10f);
            stage.Faces.Open(clerk, 24, 10f);
            stage.Pass(0.5f);
            stage.Faces.Shut(clerk, 14, 1f);
            stage.Faces.ShutOthers(clerk, 14, 1f);
            stage.Pass(0.5f);
            Assert.That(clerk.Look.Face[3], Is.EqualTo(1f));
            Assert.That(clerk.Look.Face[10], Is.EqualTo(0.5f).Within(NEARLY));
            Assert.That(clerk.Look.Face[24], Is.EqualTo(0.5f).Within(NEARLY));
            Assert.That(clerk.Look.Face[14], Is.EqualTo(0.5f).Within(NEARLY));
        }

        [Test]
        public void OneThatIsBeingShutKeepsItsRate()
        {
            stage.Faces.Open(clerk, 1, 10f);
            stage.Pass(0.5f);
            stage.Faces.Open(clerk, 2, 1f);
            stage.Faces.ShutOthers(clerk, 2, 1f);
            stage.Pass(0.2f);
            stage.Faces.Open(clerk, 3, 4f);
            stage.Faces.ShutOthers(clerk, 3, 4f);
            stage.Pass(0.1f);
            Assert.That(clerk.Look.Face[1], Is.EqualTo(0.7f).Within(NEARLY));
            Assert.That(clerk.Look.Face[2], Is.EqualTo(0f).Within(NEARLY), "it goes at the new one");
        }

        [Test]
        public void TheLastCounts()
        {
            stage.Faces.Open(clerk, 1, 10f);
            stage.Pass(0.5f);
            stage.Faces.ShutOthers(clerk, 2, 1f);
            stage.Pass(0.3f);
            stage.Faces.Open(clerk, 1, 1f);
            stage.Pass(0.1f);
            Assert.That(clerk.Look.Face[1], Is.EqualTo(0.8f).Within(NEARLY), "it opens again");
            stage.Faces.ShutOthers(clerk, 2, 4f);
            stage.Pass(0.1f);
            Assert.That(clerk.Look.Face[1], Is.EqualTo(0.4f).Within(NEARLY), "and is shut at the new rate");
        }

        [Test]
        public void ItIsShutAtOnce()
        {
            stage.Faces.Open(clerk, 1, 10f);
            stage.Faces.Open(clerk, 12, 10f);
            stage.Pass(0.5f);
            stage.Faces.Clear(clerk, 1);
            stage.Pass(0.02f);
            Assert.That(clerk.Look.Face[1], Is.EqualTo(0f));
            Assert.That(clerk.Look.Face[12], Is.EqualTo(1f));
            stage.Faces.Clear(clerk, 12);
            stage.Pass(0.02f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(0f), "also the last one");
        }

        [Test]
        public void EachHasAFaceOfHisOwn()
        {
            Entity guard = stage.Add("classname", "character_guard");
            guard.Look.Face[5] = 0.25f;
            stage.Faces.Open(clerk, 1, 10f);
            stage.Pass(0.5f);
            Assert.That(guard.Look.Face[1], Is.EqualTo(0f));
            Assert.That(guard.Look.Face[5], Is.EqualTo(0.25f), "nobody asked for his");
        }

        [TestCase(Halt.Game)]
        [TestCase(Halt.All)]
        public void ItStandsStillWithTheGame(Halt halt)
        {
            stage.Faces.Open(clerk, 12, 1f);
            stage.Pass(0.3f);
            stage.Pass(3f, null, halt);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(0.3f).Within(NEARLY));
            stage.Pass(0.3f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(0.6f).Within(NEARLY));
        }

        [Test]
        public void WhatThereIsNotDoesNothing()
        {
            stage.Faces.Open(clerk, -1, 1f);
            stage.Faces.Open(clerk, 25, 1f);
            stage.Faces.Shut(clerk, 25, 1f);
            stage.Faces.Clear(clerk, 99);
            stage.Faces.ShutOthers(clerk, 25, 1f);
            stage.Pass(0.1f);
            Assert.That(clerk.Look.Face.Sum(), Is.EqualTo(0f));
            stage.Faces.Open(clerk, 12, 10f, 3f);
            stage.Pass(1f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(1f), "a share above all");
            stage.Faces.Open(clerk, 12, 10f, -3f);
            stage.Pass(1f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(0f), "a share below nothing");
        }

        [Test]
        public void TheLevelThatWasLeftIsNotWrittenInto()
        {
            stage.Faces.Open(clerk, 12, 1f);
            stage.Pass(0.3f);
            float before = clerk.Look.Face[12];
            stage.Faces.Leave();
            stage.Pass(0.5f);
            Assert.That(clerk.Look.Face[12], Is.EqualTo(before));
        }
    }
}
