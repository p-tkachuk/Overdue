using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Overdue.Files;

namespace Overdue.Tests
{
    /// <summary>Keeping what was decoded: section 8 of the spec.</summary>
    public sealed class KeptTests
    {
        private static readonly TimeSpan LONG = TimeSpan.FromSeconds(10);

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

        // ---- Getting

        [Test]
        public void OneWhoReadsGetsTheSameThingsAndNoLineTellsOfIt()
        {
            string thing = kept.ForReaders.Get("pictures/a");

            Assert.That(thing, Is.Not.Null);
            Assert.That(log, Is.Empty);
            Assert.That(kept.Get("pictures/a"), Is.SameAs(thing));
            Assert.That(log, Is.Empty);
        }

        [Test]
        public void AThingIsReadOnce()
        {
            string first = kept.Get("a");

            Assert.That(first, Is.EqualTo("thing a"));
            Assert.That(kept.Get("a"), Is.SameAs(first));
            Assert.That(read, Is.EqualTo(new[] { "a" }));
        }

        [Test]
        public void WhatHadToBeWaitedForIsLoggedOnceWithItsPath()
        {
            kept.Get("pictures/a");
            kept.Get("pictures/a");

            Assert.That(log.Count, Is.EqualTo(1));
            Assert.That(log.Single(), Does.Contain("pictures/a"));
        }

        [Test]
        public void PathsThatDifferInCaseOrSlashesAreTheSameThing()
        {
            string first = kept.Get("Pictures/Wall");

            Assert.That(kept.Get("pictures\\wall"), Is.SameAs(first));
            Assert.That(read, Is.EqualTo(new[] { "Pictures/Wall" }));
        }

        [Test]
        public void WhatIsNotThereIsNullAndLoggedOnce()
        {
            Assert.That(kept.Get("none"), Is.Null);
            Assert.That(kept.Get("none"), Is.Null);

            Assert.That(read.Count, Is.EqualTo(1));
            Assert.That(log.Count, Is.EqualTo(1));
            Assert.That(log.Single(), Does.Contain("none"));
        }

        [Test]
        public void WhatCannotBeReadIsNullAndLoggedOnceWithTheError()
        {
            Assert.That(kept.Get("broken"), Is.Null);
            Assert.That(kept.Get("broken"), Is.Null);

            Assert.That(read.Count, Is.EqualTo(1));
            Assert.That(log.Count, Is.EqualTo(1));
            Assert.That(log.Single(), Does.Contain("broken").And.Contain("it is torn"));
        }

        // ---- Asking ahead

        [Test]
        public void WhatIsAskedForAheadIsReadOnAnotherThreadAndNotLogged()
        {
            int thread = 0;
            using var other = new Kept<string>(
                path =>
                {
                    thread = Thread.CurrentThread.ManagedThreadId;
                    return path;
                },
                thing => 1, 0, log.Enqueue);
            other.Ahead("a");
            WaitUntilReady(other);

            Assert.That(thread, Is.Not.EqualTo(0).And.Not.EqualTo(Thread.CurrentThread.ManagedThreadId));
            Assert.That(other.Get("a"), Is.EqualTo("a"));
            Assert.That(log, Is.Empty);
        }

        [Test]
        public void ItIsReadyWhenAllHasBeenReadAndAheadDoesNotWait()
        {
            Assert.That(kept.IsReady, Is.True);
            reading.Close("a");
            kept.Ahead("a");
            kept.Ahead("b");
            kept.Ahead("broken");
            kept.Ahead("none");

            Assert.That(kept.IsReady, Is.False);
            reading.Open("a");
            WaitUntilReady(kept);
            Assert.That(read, Is.EquivalentTo(new[] { "a", "b", "broken", "none" }));
        }

        [Test]
        public void AskingAheadAgainDoesNothingMore()
        {
            kept.Get("a");
            reading.Close("b");
            foreach (string path in new[] { "a", "A", "b", "b", "B" })
            {
                kept.Ahead(path);
            }

            reading.Open("b");
            WaitUntilReady(kept);
            kept.Ahead("b");
            WaitUntilReady(kept);
            Assert.That(read, Is.EqualTo(new[] { "a", "b" }));
        }

        [Test]
        public void WhatFailedAheadIsLoggedOnce()
        {
            kept.Ahead("broken");
            kept.Ahead("none");
            WaitUntilReady(kept);
            Assert.That(log.Count, Is.EqualTo(2));

            Assert.That((kept.Get("broken"), kept.Get("none")), Is.EqualTo(((string)null, (string)null)));
            kept.Ahead("broken");
            WaitUntilReady(kept);
            Assert.That(log.Count, Is.EqualTo(2));
            Assert.That(read.Count, Is.EqualTo(2));
        }

        [Test]
        public void WhatFailedIsInTheLogOnceAllIsReady()
        {
            for (int round = 0; round < 50; round++)
            {
                int lines = 0;
                using var some = new Kept<string>(_ => null, thing => 1, 0, _ => Interlocked.Increment(ref lines));
                some.Ahead("none");
                WaitUntilReady(some);
                Assert.That(lines, Is.EqualTo(1));
            }
        }

        [Test]
        public void TheyAreBegunInOrder()
        {
            string[] paths = Enumerable.Range(0, 200).Select(number => number.ToString()).ToArray();
            foreach (string path in paths)
            {
                kept.Ahead(path);
            }

            WaitUntilReady(kept);

            // Several threads may read at once, so that neighbours change places, and one that is held up may be late.
            int[] order = read.Select(int.Parse).ToArray();
            Assert.That(order.OrderBy(number => number), Is.EqualTo(Enumerable.Range(0, paths.Length)));
            Assert.That(order.Where((number, index) => Math.Abs(number - index) > 20).Count(), Is.LessThan(20));
        }

        [Test]
        public void GetWaitsForTheThreadThatIsReadingItAndLogsThat()
        {
            reading.Close("a");
            kept.Ahead("a");
            WaitFor(() => read.Contains("a"));
            using var isAsking = new ManualResetEventSlim(false);
            Task<string> waiting = Task.Run(() =>
            {
                isAsking.Set();
                return kept.Get("a");
            });
            Assert.That(isAsking.Wait(LONG), Is.True);
            Assert.That(waiting.Wait(200), Is.False);

            reading.Open("a");
            Assert.That(waiting.Wait(LONG), Is.True);
            Assert.That(waiting.Result, Is.EqualTo("thing a"));
            Assert.That(read, Is.EqualTo(new[] { "a" }));
            Assert.That(log.Count, Is.EqualTo(1));
        }

        [Test]
        public void GetDoesNotWaitForOthers()
        {
            string[] paths = Enumerable.Range(0, 100).Select(number => number.ToString()).ToArray();
            foreach (string path in paths)
            {
                reading.Close(path);
                kept.Ahead(path);
            }

            kept.Ahead("last");
            Task<string> asked = Task.Run(() => kept.Get("last"));
            Assert.That(asked.Wait(LONG), Is.True);
            Assert.That(asked.Result, Is.EqualTo("thing last"));
            Assert.That(kept.IsReady, Is.False);
            Assert.That(Enumerable.Contains(read, "last"), Is.True);

            reading.OpenAll();

            WaitUntilReady(kept);
            Assert.That(read.Count(path => path == "last"), Is.EqualTo(1));
        }

        [Test]
        public void ManyThreadsMayAskForTheSame()
        {
            reading.Close("a");
            Task<string>[] asked = Enumerable.Range(0, 8).Select(_ => Task.Run(() => kept.Get("a"))).ToArray();
            WaitFor(() => read.Contains("a"));
            reading.Open("a");

            Assert.That(Task.WaitAll(asked, LONG), Is.True);
            Assert.That(asked.Select(one => one.Result).Distinct().Count(), Is.EqualTo(1));
            Assert.That(read.Count, Is.EqualTo(1));
        }

        // ---- From level to level

        [Test]
        public void NothingIsLetGoWhileALevelLasts()
        {
            foreach (string path in new[] { "a", "b", "c", "a", "b", "c" })
            {
                kept.Get(path);
            }

            Assert.That(read.Count, Is.EqualTo(3));
        }

        [Test]
        public void WhatTheLevelAskedForStaysHoweverMuchItIs()
        {
            kept.Get("a");
            kept.Ahead("b");
            WaitUntilReady(kept);
            kept.EndLevel();

            kept.Get("a");
            kept.Get("b");
            Assert.That(read.Count, Is.EqualTo(2));
        }

        [Test]
        public void WhatNobodyAskedForInTheLevelGoesWhenThereIsNoRoom()
        {
            kept.Get("a");
            kept.Get("b");
            kept.EndLevel();
            kept.Get("b");
            kept.EndLevel();

            kept.Get("b");
            Assert.That(read, Is.EqualTo(new[] { "a", "b" }));
            kept.Get("a");
            Assert.That(read, Is.EqualTo(new[] { "a", "b", "a" }));
        }

        [Test]
        public void AskingAheadForWhatIsThereCountsAsAskingForIt()
        {
            kept.Get("a");
            kept.EndLevel();
            kept.Ahead("a");
            kept.EndLevel();
            kept.EndLevel();

            kept.Get("a");
            Assert.That(read.Count, Is.EqualTo(2), "kept by the second end, let go by the third");
        }

        [Test]
        public void WhatWasAskedForTheLongestAgoGoesFirst()
        {
            // Each thing takes up 10 bytes, and there is room for two that the level did not ask for.
            using var some = new Kept<string>(reading.Read, thing => 10, 20, log.Enqueue);
            foreach (string path in new[] { "a", "b", "c", "d", "a" })
            {
                some.Get(path);
            }

            some.EndLevel();
            some.Get("x");
            some.EndLevel();

            Assert.That(read.Count, Is.EqualTo(5));
            foreach (string path in new[] { "d", "a", "x" })
            {
                some.Get(path);
            }

            Assert.That(read.Count, Is.EqualTo(5), "d and a were asked for last, and x in the level that ended");
            some.Get("b");
            some.Get("c");
            Assert.That(read.Count, Is.EqualTo(7));
        }

        [Test]
        public void ASizeIsAskedForOnce()
        {
            int asked = 0;
            using var some = new Kept<string>(
                reading.Read,
                thing =>
                {
                    Interlocked.Increment(ref asked);
                    return 10;
                },
                100, log.Enqueue);
            some.Get("a");
            some.Get("a");
            some.EndLevel();
            some.EndLevel();
            some.Get("a");

            Assert.That(asked, Is.EqualTo(1));
        }

        [Test]
        public void TheNextLevelTriesAgainWhatFailed()
        {
            kept.Get("broken");
            kept.EndLevel();
            kept.Get("broken");

            Assert.That(read.Count, Is.EqualTo(2));
            Assert.That(log.Count, Is.EqualTo(2));
        }

        [Test]
        public void AfterItsEndNothingMoreIsBegun()
        {
            string[] paths = Enumerable.Range(0, 100).Select(number => number.ToString()).ToArray();
            foreach (string path in paths)
            {
                reading.Close(path);
                kept.Ahead(path);
            }

            WaitFor(() => !read.IsEmpty);
            Task end = Task.Run(() => kept.Dispose());
            Thread.Sleep(100);
            reading.OpenAll();

            Assert.That(end.Wait(LONG), Is.True);
            Thread.Sleep(100);
            Assert.That(read.Count, Is.LessThan(paths.Length));
        }

        // ---- Helpers

        private static void WaitUntilReady(Kept<string> some) => WaitFor(() => some.IsReady);

        private static void WaitFor(Func<bool> isSo) =>
            Assert.That(SpinWait.SpinUntil(isSo, LONG), Is.True, "It takes too long.");
    }
}
