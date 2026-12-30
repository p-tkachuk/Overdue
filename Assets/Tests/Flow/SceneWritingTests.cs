using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Overdue.Flow;

namespace Overdue.Tests
{
    /// <summary>
    /// A scene is kept without the game waiting for the disk, and nobody who looks finds less for that.
    /// </summary>
    public sealed class SceneWritingTests
    {
        private const string SAVE = "save/global/anoxsave5.sav";
        private const string OTHER_SAVE = "save/global/anoxsave20.sav";
        private const string LIST = "save/global/anoxcin.lst";

        private static readonly byte[] OLD = { 1 };

        private FlowStage stage;

        [SetUp]
        public void MakeStage() => stage = new FlowStage();

        [TearDown]
        public void LetGo() => stage.Dispose();

        [Test]
        public void ASceneThatBeginsDoesNotWaitForTheDisk()
        {
            // The first time .NET makes its code. An old file that another program has open is tried for a quarter of a
            // second before it is given up.
            stage.Flow.Note(20, "Then", "b");
            stage.Write(SAVE, OLD);
            using (Occupied())
            {
                var watch = Stopwatch.StartNew();
                stage.Flow.Note(5, "First", "a");
                Assert.That(watch.Elapsed, Is.LessThan(TimeSpan.FromMilliseconds(100)));
                Assert.That(stage.Flow.SeenScenes(), Has.Count.EqualTo(1), "what was not written is not listed");
            }

            Assert.That(File.ReadAllBytes(stage.Place(SAVE)), Is.EqualTo(OLD));
        }

        [Test]
        public void ItIsSavedAsTheGameWasWhenItBegan()
        {
            // Nothing can be written before all of this is done, as the first has to wait for the other program.
            stage.Write(SAVE, OLD);
            using (Occupied())
            {
                stage.Flow.Note(5, "First", "a");
                stage.Numbers.Set("mark", 9);
                stage.Flow.Note(20, "Then", "b");
                stage.Numbers.Set("mark", 10);
                stage.Enter("hall");
            }

            stage.Flow.AwaitFiles();
            Assert.That(File.ReadAllBytes(stage.Place(OTHER_SAVE)), Is.EqualTo(FlowSaves.FileOf("yard", "Then\nb", 9)));
        }

        [Test]
        public void WhoWaitsForAllFindsAll()
        {
            stage.Write(SAVE, OLD);
            using (Occupied())
            {
                stage.Flow.Note(5, "First", "a");
                stage.Flow.Note(20, "Then", "b");
                stage.Flow.AwaitFiles();
                Assert.That(Files(), Is.EquivalentTo(new[] { SAVE, OTHER_SAVE, LIST }));
            }

            Assert.That(stage.Flow.SeenScenes().Select(scene => scene.Number), Is.EqualTo(new[] { 20 }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ASceneThatIsSeenAgainIsLoadedAsItWasLast(bool isWatched)
        {
            stage.Flow.Note(5, "First", "a");
            SeenScene scene = stage.Flow.SeenScenes().Single();
            stage.Numbers.Set("mark", 9);
            stage.Flow.Note(5, "First", "a");

            Assert.That(isWatched ? stage.Flow.Watch(scene) : stage.Flow.Load("global/5"));
            Assert.That(stage.Flow.Take().Save.Played, Is.EqualTo(9000));
        }

        [Test]
        public void WhatNobodyForesawStopsNeitherTheNextNorTheGame()
        {
            // A title that is none comes from no script, and no list can have it.
            stage.Flow.Note(7, null, "b");
            stage.Flow.Note(5, "First", "a");
            int[] seen = stage.Flow.SeenScenes().Select(scene => scene.Number).ToArray();
            Assert.That(seen, Has.Member(5));
            Assert.That(stage.Log.Count > 0 || seen.Contains(7), "nobody is told of it");

            stage.Flow.Note(7, null, "b");
            stage.Flow.AwaitFiles();
        }

        [Test]
        public void AtNoMomentIsThereHalfASave()
        {
            stage.Write(SAVE, OLD);
            var title = new string('t', 4000000);
            long whole = FlowSaves.FileOf("yard", title + "\na").Length;
            var watch = Stopwatch.StartNew();
            stage.Flow.Note(5, title, "a");
            for (long size = 0; size != whole;)
            {
                var file = new FileInfo(stage.Place(SAVE));
                size = file.Exists ? file.Length : 0;
                Assert.That(size == whole || size == OLD.Length, $"there is a file of {size} bytes");
                Assert.That(watch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
            }

            stage.Flow.AwaitFiles();
        }

        [Test]
        public void TheWritingDoesNotNeedTheThreadThatWaitsForIt()
        {
            // What is handed back to the thread of a level, as "await" does it there, runs in its next frame. There is
            // none while it waits.
            var level = new Thread(() =>
            {
                SynchronizationContext.SetSynchronizationContext(new NoNextFrame());
                stage.Flow.Note(5, "First", "a");
                stage.Flow.Note(20, "Then", "b");
                stage.Flow.AwaitFiles();
            }) { IsBackground = true };
            level.Start();

            Assert.That(level.Join(TimeSpan.FromSeconds(10)), "it waits for ever");
        }

        private IDisposable Occupied() =>
            new FileStream(stage.Place(SAVE), FileMode.Open, FileAccess.Read, FileShare.None);

        // Those that are there now, without waiting for any.
        private string[] Files() => Directory.GetFiles(stage.Place("save/global"))
            .Select(path => "save/global/" + Path.GetFileName(path)).ToArray();

        private sealed class NoNextFrame : SynchronizationContext
        {
            public override void Post(SendOrPostCallback work, object state)
            {
            }
        }
    }
}
