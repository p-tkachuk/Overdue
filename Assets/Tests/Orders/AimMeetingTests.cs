using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The entries that run when two meet.</summary>
    public sealed class AimMeetingTests
    {
        private AimStage stage;
        private Entity crate, shot;

        [SetUp]
        public void SetUp()
        {
            stage = new AimStage();
            crate = stage.AddCrate("crate", new Vector3(100f, 0f, 0f));
            shot = stage.AddFlyer("shot", Vector3.Zero);
        }

        [Test]
        public void ThePairsAreKeptInTheirOrder()
        {
            stage.Say(
                "SetCollisionCallback  crate shot\t5:10", "SetCollisionCallback door crate 5:20 more",
                "SetCollisionCallback crate shot 5:10");

            Assert.That(
                stage.Story.Pairs.Select(pair => $"{pair.First} {pair.Second} {pair.Entry}"),
                Is.EqualTo(new[] { "crate shot 5:10", "door crate 5:20", "crate shot 5:10" }));
        }

        [Test]
        public void NoMoreThanNineAreKept()
        {
            for (int number = 1; number <= 11; number++)
            {
                stage.Say($"SetCollisionCallback crate shot 5:{number}");
            }

            Assert.That(stage.Story.Pairs, Has.Count.EqualTo(9));
            Assert.That(stage.Story.Pairs[8].Entry, Is.EqualTo("5:9"));
            Assert.That(stage.Logged, Is.Not.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheTwoAreNamedInTheOrderOfThePair(bool isTurnedAbout)
        {
            stage.Say("SetCollisionCallback SHOT Crate 5:10", "SetCollisionCallback crate shot 5:20");
            string first = null, second = null;
            stage.Requests.Does["5:10"] = () => first = Two();
            stage.Requests.Does["5:20"] = () => second = Two();

            stage.Run.Meet(isTurnedAbout ? shot : crate, isTurnedAbout ? crate : shot);

            Assert.That(stage.Requests.Entries, Is.EqualTo(new[] { "5:10", "5:20" }));
            Assert.That(first, Is.EqualTo($"{shot.Number} {crate.Number}"));
            Assert.That(second, Is.EqualTo($"{crate.Number} {shot.Number}"));
        }

        [Test]
        public void OnlyThoseClassesCount()
        {
            stage.Say(
                "SetCollisionCallback crate crate 5:10", "SetCollisionCallback crates shot 5:20",
                "SetCollisionCallback worldspawn shot 5:30", "SetCollisionCallback crate character_hero 5:40");

            stage.Run.Meet(crate, shot);
            Assert.That(stage.Requests.Entries, Is.Empty);

            stage.Run.Meet(stage.Hero, crate);
            Assert.That(stage.Requests.Entries, Is.EqualTo(new[] { "5:40" }));
            Assert.That(Two(), Is.EqualTo($"{crate.Number} {stage.Hero.Number}"));
        }

        [Test]
        public void TwoOfOneClassRunAnEntryOnce()
        {
            stage.AddCrate("other", new Vector3(200f, 0f, 0f));
            stage.Say("SetCollisionCallback crate crate 5:10");

            stage.Run.Meet(crate, stage.Level.Find((int)stage.Number("other")));

            Assert.That(stage.Requests.Entries, Is.EqualTo(new[] { "5:10" }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WhenOneOfThemIsGoneNoMoreEntriesRun(bool isFirst)
        {
            stage.Say("SetCollisionCallback crate shot 5:10", "SetCollisionCallback crate shot 5:20");
            stage.Requests.Does["5:10"] = () => stage.Level.Remove(isFirst ? crate : shot);

            stage.Run.Meet(crate, shot);

            Assert.That(stage.Requests.Entries, Is.EqualTo(new[] { "5:10" }));
        }

        [Test]
        public void WhoFliesMeetsThoseInHisWayAndTheMap()
        {
            stage.Space.AddWall(-Vector3.UnitY, -100f);
            stage.Say("SetCollisionCallback worldspawn shot 5:10", "SetCollisionCallback shot crate 5:20");

            stage.Say("AI_SetVelocityXYZ shot 1000 0 0").Tick();
            Assert.That(stage.Requests.Entries, Is.EqualTo(new[] { "5:20" }));
            Assert.That(Two(), Is.EqualTo($"{shot.Number} {crate.Number}"));

            stage.Say("AI_SetVelocityXYZ shot 0 1000 0").Tick();
            Assert.That(stage.Requests.Entries, Is.EqualTo(new[] { "5:20", "5:10" }));
            Assert.That(Two(), Is.EqualTo($"0 {shot.Number}"));
        }

        [Test]
        public void ThePairsOfTheStoryCountInEveryLevel()
        {
            stage.Say("SetCollisionCallback crate shot 5:10");
            stage.Leave();
            stage.Enter(() =>
            {
                stage.AddCrate("crate", Vector3.Zero);
                stage.AddFlyer("shot", Vector3.One);
            });
            stage.Story.Pairs.Add(new ClassPair("shot", "crate", "5:20"));

            stage.Run.Meet(
                stage.Level.Find((int)stage.Number("crate")), stage.Level.Find((int)stage.Number("shot")));

            Assert.That(stage.Requests.Entries, Is.EqualTo(new[] { "5:10", "5:20" }));
        }

        [Test]
        public void FlyingAndMeetingMakeNoGarbage()
        {
            stage.Say("SetCollisionCallback crate door 5:10", "SetCollisionCallback worldspawn crate 5:20");
            for (int number = 0; number < 50; number++)
            {
                stage.AddFlyer("flyer", new Vector3(0f, 1000f * (number + 1), 0f));
                stage.Say("AI_SetVelocityXYZ flyer 10 0 0");
            }

            stage.Tick(2);
            stage.Run.Meet(stage.Hero, crate);
            long before = GC.GetAllocatedBytesForCurrentThread();
            stage.Tick(10);
            for (int time = 0; time < 100; time++)
            {
                stage.Run.Meet(stage.Hero, crate);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(1000));
        }

        private string Two() => $"{stage.Number("collideA")} {stage.Number("collideB")}";
    }
}
