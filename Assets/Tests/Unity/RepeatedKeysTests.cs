using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.App;
using Overdue.Play;

namespace Overdue.Tests
{
    /// <summary>The keys that go down again and again while they are held.</summary>
    public sealed class RepeatedKeysTests
    {
        private const float FRAME = 0.125f;

        [TestCase("BACKSPACE", 7)]
        [TestCase("PGDN", 7)]
        [TestCase("DOWNARROW", 1)]
        public void AFewGoDownAgainWhileTheyAreHeld(string key, int times)
        {
            // It goes down in the first frame. The next time is half a second later, and then it is in every frame.
            Assert.That(Frames(10, FRAME, new KeyChange(key, true)), Is.EqualTo(times));
        }

        /// <summary>The frames do not fall on the times when it goes down, and it is as quick all the same.</summary>
        [TestCase(1f / 64f, 96)]
        [TestCase(1f / 48f, 72)]
        public void ThirtyGoDownInASecondHoweverLongAFrameIs(float frame, int count)
        {
            // Half a second passes before the second one.
            Assert.That(Frames(count, frame, new KeyChange("PGUP", true)) - 1, Is.InRange(29, 31));
        }

        [Test]
        public void ItEndsAsTheKeyGoesUpAndAsAnotherGoesDown()
        {
            var keys = new RepeatedKeys();
            keys.Add(new List<KeyChange> { new KeyChange("PGUP", true) }, FRAME);
            keys.Add(new List<KeyChange> { new KeyChange("A", true) }, FRAME);
            Assert.That(Later(keys), Is.Empty);

            keys.Add(new List<KeyChange> { new KeyChange("PGUP", true) }, FRAME);
            keys.Add(new List<KeyChange> { new KeyChange("PGUP", false) }, FRAME);
            Assert.That(Later(keys), Is.Empty);
        }

        private static int Frames(int count, float seconds, KeyChange first)
        {
            var keys = new RepeatedKeys();
            var all = new List<KeyChange>();
            for (int frame = 0; frame < count; frame++)
            {
                var changes = new List<KeyChange>();
                if (frame == 0)
                {
                    changes.Add(first);
                }

                keys.Add(changes, seconds);
                all.AddRange(changes);
            }

            return all.Count(change => change.Key == first.Key && change.IsDown);
        }

        private static List<KeyChange> Later(RepeatedKeys keys)
        {
            var changes = new List<KeyChange>();
            keys.Add(changes, 1f);
            return changes;
        }
    }
}
