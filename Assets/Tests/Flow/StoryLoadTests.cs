using System;
using System.Collections.Generic;
using NUnit.Framework;
using Overdue.Flow;

namespace Overdue.Tests
{
    /// <summary>The save of a story alone goes on in the map to which its line leads (section 3 of the spec).</summary>
    public sealed class StoryLoadTests
    {
        private const string FILE = "save/somebody/newsave0000000A.sav";

        private FlowStage stage;

        [SetUp]
        public void SetUp() => stage = new FlowStage();

        [TearDown]
        public void TearDown() => stage.Dispose();

        [TestCase("map hall", null, false)]
        [TestCase("MAP hall fromyard", "fromyard", false)]
        [TestCase("map hall yard", null, false)]
        [TestCase("map hall Cinematic", null, true)]
        [TestCase("map  hall  fromyard  cinematic", "fromyard", true)]
        [TestCase("map hall\tfromyard cinematic\t", "fromyard", true)]
        public void ItGoesOnWhereItsLineLeads(string line, string start, bool isBetweenScenes)
        {
            Put(line);

            Assert.That(stage.Flow.Load("newsave0000000A"), Is.True);

            Journey journey = stage.Flow.Take();
            Assert.That(journey?.Save?.Line, Is.EqualTo(line));
            Assert.That((journey.MapName, journey.Start, journey.IsBetweenScenes, journey.IsNew, journey.Entry),
                Is.EqualTo(("hall", start, isBetweenScenes, true, (string)null)));
        }

        [Test]
        public void ItsStoryIsThereWhenTheMapIsAnnounced()
        {
            stage.Files.All[FILE] = FlowSaves.FileOfStory("map hall", "any", stage.Now, 8);

            stage.Line("loadgame somebody/newsave0000000A 5:0001; next");
            Assert.That(stage.Console.Others, Is.Empty);
            Journey journey = stage.Travel();

            Assert.That(journey.Entry, Is.Null, "The map has its own.");
            Assert.That(stage.Numbers.Number("mark"), Is.EqualTo(8));
            Assert.That(stage.Asked.Entries, Is.EqualTo(new[] { "900:0", "900:300" }));
            Assert.That(stage.Console.Others, Is.EqualTo(new[] { "next" }));
            Assert.That(stage.Written(), Is.Empty, "Nothing is saved on this way.");
        }

        [TestCase("map attic")]
        [TestCase("map")]
        [TestCase("")]
        [TestCase("quit")]
        [TestCase("hall")]
        public void ALineThatLeadsNowhereCannotBeLoaded(string line)
        {
            Put(line);

            Assert.That(stage.Flow.Load("newsave0000000A"), Is.False);

            Assert.That(stage.Flow.Take(), Is.Null);
            Assert.That(stage.Log, Is.Not.Empty);
            Assert.That(stage.Asked.Quits, Is.Zero);
        }

        [Test]
        public void TheKeysStayAsTheyAre()
        {
            stage.Keys.Bind(3, "jump");
            stage.Keys.Push();
            stage.Keys.Bind(1, "duck");
            Put("map hall");
            stage.Flow.Load("newsave0000000A");

            stage.Flow.Take();

            Assert.That(stage.Keys.Restores, Is.Zero);
            Assert.That(stage.Keys.Sets, Is.EqualTo(new List<string[]>
            {
                new[] { "+walk", "+turn", "menu", "jump" }, new[] { "+walk", "duck", "menu", "jump" },
            }));
        }

        [Test]
        public void ItComesTooLateLikeAnyOther()
        {
            Put("map hall");
            stage.Flow.Go("yard", null);
            stage.Settings["storysave"] = "The Yard";

            Assert.That(stage.Flow.Load("newsave0000000A"), Is.True);

            Assert.That(stage.Flow.Take()?.MapName, Is.EqualTo("yard"));
            Assert.That(stage.Settings["storysave"], Is.EqualTo("The Yard"), "It has not been taken up.");
        }

        [Test]
        public void ALevelOfASaveIsNotNew()
        {
            stage.Install("somebody/anoxsave1");
            stage.Flow.Load("1");

            Assert.That(stage.Flow.Take()?.IsNew, Is.False);
        }

        private void Put(string line) => stage.Files.All[FILE] = FlowSaves.FileOfStory(line, "any", stage.Now);
    }
}
