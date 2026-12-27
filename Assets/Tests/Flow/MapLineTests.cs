using NUnit.Framework;
using Overdue.Flow;

namespace Overdue.Tests
{
    /// <summary>The lines of the console that lead somewhere (sections 2 and 3 of the spec).</summary>
    public sealed class MapLineTests
    {
        [TestCase("map hall", null, false)]
        [TestCase("MAP hall fromyard", "fromyard", false)]
        [TestCase("map hall FromYard", "FromYard", false)]
        [TestCase("map hall yard", null, false)]
        [TestCase("map hall cinematic", null, true)]
        [TestCase("map hall Cinematic", null, true)]
        [TestCase("map hall fromyard cinematic", "fromyard", true)]
        public void AMapLeadsIntoIt(string line, string start, bool isBetweenScenes)
        {
            using var stage = new FlowStage();

            stage.Line(line);

            Journey journey = stage.Flow.Take();
            Assert.That(journey, Is.Not.Null);
            Assert.That(journey.MapName, Is.EqualTo("hall"));
            Assert.That(journey.Start, Is.EqualTo(start));
            Assert.That(journey.IsBetweenScenes, Is.EqualTo(isBetweenScenes));
            Assert.That(journey.Save, Is.Null);
            Assert.That(journey.Entry, Is.Null);
        }

        [TestCase("map attic")]
        [TestCase("map")]
        [TestCase("map \"\"")]
        [TestCase("loadgame 3")]
        public void WhatLeadsNowhereLetsTheLinesBehindItGoOn(string line)
        {
            using var stage = new FlowStage();

            stage.Line(line + "; next");

            Assert.That(stage.Flow.Take(), Is.Null);
            Assert.That(stage.Log, Is.Not.Empty);
            Assert.That(stage.Console.Others, Is.EqualTo(new[] { "next" }));
        }

        [Test]
        public void TheLinesBehindAJourneyThatComesTooLateWaitToo()
        {
            using var stage = new FlowStage();
            stage.Install(FlowStage.USER + "/anoxsave3");
            stage.Flow.Go("yard", null);

            stage.Line("map hall; next");

            Assert.That(stage.Console.Others, Is.Empty);
            Assert.That(stage.Flow.Load("3"), Is.True);
            Assert.That(stage.Flow.Take()?.MapName, Is.EqualTo("yard"));
        }

        [TestCase("map hall")]
        [TestCase("loadgame 3")]
        public void TheLinesBehindAJourneyAreForTheNextLevel(string line)
        {
            using var stage = new FlowStage();
            stage.Install(FlowStage.USER + "/anoxsave3");

            stage.Line(line + "; next");
            Assert.That(stage.Console.Others, Is.Empty);

            stage.Travel();
            Assert.That(stage.Console.Others, Is.EqualTo(new[] { "next" }));
        }

        [Test]
        public void ALineLoadsASaveWithAnEntry()
        {
            using var stage = new FlowStage();
            stage.Install("other/anoxsave3");

            stage.Line("loadgame other/3 5:0001");

            Journey journey = stage.Flow.Take();
            Assert.That(journey?.Save?.Comment, Is.EqualTo("comment of other/anoxsave3"));
            Assert.That(journey.Entry, Is.EqualTo("5:0001"));
        }

        [Test]
        public void ALineSavesAlsoWhenThePlayerMayNot()
        {
            using var stage = new FlowStage();
            stage.Numbers.Set("anox_no_save", 1);

            stage.Line("savegame 0");

            Assert.That(stage.Written(), Is.EqualTo(new[] { "save/somebody/anoxsave0.sav" }));
        }

        [TestCase("savegame")]
        [TestCase("savegame x")]
        [TestCase("savegame 1 2")]
        [TestCase("savegame 10000")]
        [TestCase("savegame -1")]
        public void ALineSavesOnlyIntoASlot(string line)
        {
            using var stage = new FlowStage();

            stage.Line(line);

            Assert.That(stage.Written(), Is.Empty);
        }

        [Test]
        public void ALineEndsTheProgram()
        {
            using var stage = new FlowStage();

            stage.Line("quit");

            Assert.That(stage.Asked.Quits, Is.EqualTo(1));
        }
    }
}
