using System.Collections.Concurrent;
using System.Linq;
using NUnit.Framework;
using Overdue.Files;

namespace Overdue.Tests
{
    /// <summary>Under which names a thing is kept, whether it is there, and what is kept for good.</summary>
    public sealed class KeptNamesTests
    {
        private MadeUpReading reading;
        private ConcurrentQueue<string> read;
        private ConcurrentQueue<string> log;
        private Kept<string> kept;

        [SetUp]
        public void Make()
        {
            reading = new MadeUpReading();
            read = reading.Begun;
            log = new ConcurrentQueue<string>();
            kept = new Kept<string>(reading.Read, thing => thing.Length, 0, log.Enqueue);
        }

        [TearDown]
        public void End()
        {
            reading.OpenAll();
            kept.Dispose();
        }

        [Test]
        public void ItSaysWhetherThereIsNothingToWaitFor()
        {
            Assert.That(kept.IsRead("a"), Is.False, "nobody asked for it");
            reading.Close("a");
            kept.Ahead("a");
            Assert.That(kept.IsRead("a"), Is.False, "it is being read");
            Assert.That(log, Is.Empty, "The question alone waits for nothing.");
            reading.Open("a");
            kept.Get("a");
            Assert.That(kept.IsRead("A"), Is.True);
            kept.Get("none");
            Assert.That(kept.IsRead("none"), Is.True, "it is known that there is none");
        }

        [Test]
        public void ASeparatorBeforeAPathMakesNoDifference()
        {
            string first = kept.Get("/pictures/wall");

            Assert.That(kept.Get("pictures/wall"), Is.SameAs(first));
        }

        [Test]
        public void EndingsMakeADifferenceOnlyWhereTheyAreSaidTo()
        {
            Assert.That(kept.Get("wall.pcx"), Is.Not.SameAs(kept.Get("wall.tga")));
            using var some = new Kept<string>(reading.Read, thing => 1, 0, log.Enqueue, goesByEnding: false);
            string first = some.Get("pictures/wall.tga");

            Assert.That(some.Get("pictures/wall"), Is.SameAs(first));
            Assert.That(some.Get("Pictures/Wall.PCX"), Is.SameAs(first));
            Assert.That(some.Get("pictures/walls.tga"), Is.Not.SameAs(first));
            Assert.That(some.Get("pic.ures/wall"), Is.Not.SameAs(some.Get("pic")));
        }

        [Test]
        public void WhatIsKeptForGoodIsNeverLetGo()
        {
            kept.KeepForGood("a");
            kept.Get("b");
            Assert.That(log, Has.None.Contains("a had to be waited for"));
            for (int level = 0; level < 3; level++)
            {
                kept.EndLevel();
            }

            kept.Get("a");
            Assert.That(read, Is.EqualTo(new[] { "a", "b" }));
            kept.Get("b");
            Assert.That(read, Is.EqualTo(new[] { "a", "b", "b" }));
        }

        [TestCase("none")]
        [TestCase("broken")]
        public void WhatCannotBeKeptForGoodHasItsLineWhenSomebodyNeedsIt(string path)
        {
            kept.KeepForGood(path);
            Assert.That(log, Is.Empty);
            Assert.That(kept.Get(path), Is.Null);
            Assert.That(log.Single(), Does.Contain(path));
        }
    }
}
