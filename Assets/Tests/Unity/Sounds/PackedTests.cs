using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Showing;
using Overdue.Sounds;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

namespace Overdue.Tests
{
    /// <summary>What only Unity can unpack: spec.md, 4.</summary>
    public sealed class PackedTests
    {
        private const float SILENCE = 0.0005f;

        // Frames in which any of these has long been unpacked: two seconds.
        private const int ENOUGH = 100;

        private SoundRoom room;

        [SetUp]
        public void Begin() => room = new SoundRoom { IsPaced = true };

        [TearDown]
        public void End() => room.Dispose();

        [UnityTest]
        public IEnumerator BytesAreHeard()
        {
            room.Begin(MadeUpSounds.PackedStairs());
            yield return room.PassUntilStairs();
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.GreaterThanOrEqualTo(0));
        }

        [UnityTest]
        public IEnumerator AFileIsHeard(
            [Values("plain", "with #1 at 100% & more", "one + two", "Музыка ü")] string folder)
        {
            string place = Path.Combine(room.Folder, folder, "stairs one.mp3");
            room.Begin(MadeUpSounds.PackedStairs(place));
            yield return room.PassUntilStairs();
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.GreaterThanOrEqualTo(0));
            Assert.That(room.Logged, Is.Empty);
        }

        [UnityTest]
        public IEnumerator ItBeginsWhereItWouldBeByThen()
        {
            HeardSound stairs = room.Begin(MadeUpSounds.PackedStairs(), at: 0.6f);
            yield return room.PassUntilStairs();
            yield return room.Listen(5);
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.EqualTo(MadeUpSounds.StairAt(stairs.At)).Within(1));
        }

        [UnityTest]
        public IEnumerator WhatIsAskedForSoonBeginsAtOnce()
        {
            Sound stairs = MadeUpSounds.PackedStairs();
            room.Heard.Soon.Add(stairs);
            yield return room.Listen(ENOUGH);
            Assert.That(room.Mixed.Loudest(), Is.LessThan(SILENCE));

            // In its first frame, as one that is not ready is heard in the next one at the earliest.
            room.Begin(stairs, at: 0.08f);
            yield return room.Listen(1);
            Assert.That(room.Mixed.Loudest(), Is.GreaterThan(MadeUpSounds.LOUDNESS / 3));
            yield return room.Pass(2);
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator WhatIsOverBeforeItIsUnpackedIsNotHeard()
        {
            room.Begin(MadeUpSounds.PackedStairs());
            yield return room.Pass(1);

            // From the very next frame on: it can be unpacked by then.
            room.Heard.Sounds.Clear();
            yield return room.Listen(ENOUGH);
            Assert.That(room.Mixed.Loudest(), Is.LessThan(SILENCE));
        }

        [UnityTest]
        public IEnumerator BehindItsEndOnlyALoopIsHeard([Values] bool isLooped)
        {
            // It has less than 2.2 seconds.
            Sound stairs = MadeUpSounds.PackedStairsSaidToLast(2.6f);
            room.Heard.Soon.Add(stairs);
            yield return room.Pass(ENOUGH);
            room.Begin(stairs, isLooped: isLooped, at: 2.3f);
            yield return room.Listen(5);
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.EqualTo(isLooped ? 0 : -1));
        }

        [UnityTest]
        public IEnumerator TheSameIsHeardTwiceAtOnce()
        {
            Sound stairs = MadeUpSounds.PackedStairs();
            room.Heard.Soon.Add(stairs);
            yield return room.Pass(ENOUGH);
            room.Begin(stairs, at: 0.1f);
            yield return room.Pass(1);
            room.Begin(stairs, at: 1.12f);
            yield return room.Listen(3);
            Assert.That(MadeUpSounds.IsIn(room.Mixed, 0) && MadeUpSounds.IsIn(room.Mixed, 5));
        }

        [UnityTest]
        public IEnumerator AWaveDoesNotWaitForIt()
        {
            room.Begin(MadeUpSounds.PackedStairs());
            room.Begin(MadeUpSounds.Tone(3000));
            yield return room.Listen(1);
            Assert.That(room.Mixed.OnTheLeft(3000), Is.GreaterThan(MadeUpSounds.LOUDNESS / 3));
        }

        [UnityTest]
        public IEnumerator WhatIsBrokenIsSaidOnce([Values] bool isThere)
        {
            // Unity may have its own word about it.
            LogAssert.ignoreFailingMessages = true;
            string place = Path.Combine(room.Folder, "broken.mp3");
            if (isThere)
            {
                Directory.CreateDirectory(room.Folder);
                File.WriteAllText(place, "This is no recording at all. " + new string('-', 5000));
            }

            var broken = new Sound("sound/made/broken.mp3", 1f, null, place);
            for (int time = 0; time < 3; time++)
            {
                room.Begin(broken);
                room.Heard.Soon.Add(broken);
                yield return room.Pass(ENOUGH);
                room.Heard.Sounds.Clear();
            }

            room.Begin(MadeUpSounds.Tone(500));
            yield return room.Listen(3);
            Assert.That(room.Logged.Count, Is.EqualTo(1));
            Assert.That(room.Logged.Single(), Does.Contain("sound/made/broken.mp3"));
            Assert.That(room.Mixed.OnTheLeft(500), Is.GreaterThan(MadeUpSounds.LOUDNESS / 2));
        }

        [UnityTest]
        public IEnumerator ALongTrackHoldsUpNoFrame()
        {
            // Twenty minutes. Unpacked as a whole they would take several seconds, and some 50 megabytes.
            Sound track = MadeUpSounds.LongPacked(600);
            room.IsPaced = false;
            yield return room.Pass(5);
            long before = Profiler.GetTotalAllocatedMemoryLong();
            room.Longest = 0;
            room.Begin(track, at: 600.05f);
            yield return room.PassUntilStairs();
            Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.GreaterThanOrEqualTo(0), "It is not heard at all.");
            Assert.That(room.Longest, Is.LessThan(1.5));
            Assert.That(Profiler.GetTotalAllocatedMemoryLong() - before, Is.LessThan(25_000_000));
        }
    }
}
