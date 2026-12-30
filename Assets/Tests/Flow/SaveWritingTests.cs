using System;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// The game is saved without waiting for the disk, and nobody who looks finds less for that. An old file that another
    /// program has open is tried for a quarter of a second before it is given up, so in these tests that is how long the
    /// disk takes.
    /// </summary>
    public sealed class SaveWritingTests
    {
        private const string SAVE = "save/somebody/anoxsave7.sav";
        private const string OTHER_SAVE = "save/somebody/anoxsave8.sav";
        private const string PHOTOGRAPH = "save/somebody/photos/anoxsave8/photo01.tga";

        // By the time at which the clock of the stage begins.
        private const string OF_STORY = "save/somebody/newsave3B9ACA00.sav";

        private static readonly TimeSpan AT_ONCE = TimeSpan.FromMilliseconds(100);
        private static readonly byte[] OLD = { 1 };

        private FlowStage stage;

        [SetUp]
        public void MakeStage() => stage = new FlowStage();

        [TearDown]
        public void LetGo() => stage.Dispose();

        [Test]
        public void TheGameGoesOnWhileItIsSaved()
        {
            // The first time .NET makes its code.
            stage.Save(8);
            stage.Write(SAVE, OLD);
            ISaveOnItsWay save;
            using (Occupied(SAVE))
            {
                var watch = Stopwatch.StartNew();
                save = stage.Flow.Save(7);
                bool isOver = save.IsOver;
                Assert.That(watch.Elapsed, Is.LessThan(AT_ONCE));
                Assert.That((isOver, save.IsWritten), Is.EqualTo((false, false)));
                stage.Flow.AwaitFiles();
            }

            Assert.That((save.IsOver, save.IsWritten), Is.EqualTo((true, false)));
            Assert.That(stage.Read(SAVE), Is.EqualTo(OLD));
        }

        [Test]
        public void ItIsSavedAsItWasWhenThePlayerAsked()
        {
            stage.Write(SAVE, OLD);
            using (Occupied(SAVE))
            {
                stage.Flow.Save(7);
                stage.Numbers.Set("mark", 9);
                stage.Story.Photographs[0] = new Photograph(FlowPictures.Of(5), new Photographed[0]);
                stage.Flow.Save(8);
                stage.Numbers.Set("mark", 10);
                stage.Story.Photographs[0] = null;
                stage.User = "another";
                stage.Enter("hall");
            }

            Assert.That(stage.Read(OTHER_SAVE), Is.EqualTo(FlowSaves.FileOf("yard", "yard", 9)));
            Assert.That(stage.Read(PHOTOGRAPH), Is.EqualTo(FlowPictures.FileOf(5)));
        }

        [Test]
        public void ALevelIsLeftMeanwhileAndTheSaveCanBeLoaded()
        {
            stage.Save(8);
            stage.Write(SAVE, OLD);
            using (Occupied(SAVE))
            {
                stage.Numbers.Set("mark", 9);
                stage.Flow.Save(7);
                stage.Flow.Save(8);
                var watch = Stopwatch.StartNew();
                stage.Flow.Leave();
                Assert.That(watch.Elapsed, Is.LessThan(AT_ONCE));

                Assert.That(stage.Flow.Load("8"), Is.True);
            }

            Assert.That(stage.Flow.Take().Save.Played, Is.EqualTo(9000));
        }

        [Test]
        public void OnTheWayIntoAMapNobodyWaitsEither()
        {
            stage.Save(8);
            stage.Write(OF_STORY, OLD);
            using (Occupied(OF_STORY))
            {
                stage.Settings["storysave"] = "The Yard";
                var watch = Stopwatch.StartNew();
                stage.Line("map hall");
                stage.Travel();
                Assert.That(watch.Elapsed, Is.LessThan(AT_ONCE));
                stage.Flow.AwaitFiles();
            }

            Assert.That(stage.Log, Is.Not.Empty, "It was tried.");
        }

        [Test]
        public void WhatNobodyForesawEndsASaveToo()
        {
            // No photograph is without a list of who is seen in it.
            stage.Story.Photographs[0] = new Photograph(FlowPictures.Of(5), null);

            Assert.That(stage.Save(7), Is.True, "The save itself is there.");

            Assert.That(stage.Log, Is.Not.Empty);
            stage.Story.Photographs[0] = null;
            Assert.That(stage.Save(7), Is.True);
        }

        private IDisposable Occupied(string path) =>
            new FileStream(stage.Place(path), FileMode.Open, FileAccess.Read, FileShare.None);
    }
}
