using System.Collections;
using NUnit.Framework;
using Overdue.Showing;
using Overdue.Sounds;
using UnityEngine;
using UnityEngine.TestTools;

namespace Overdue.Tests
{
    /// <summary>When the computer begins its sound anew: spec.md, 6. Unity tells of that only while playing.</summary>
    public sealed class ElsewhereTests
    {
        [UnityTest]
        public IEnumerator EverythingGoesOnAfterThat()
        {
            yield return new EnterPlayMode();
            using (var room = new SoundRoom { IsPaced = true })
            {
                room.Begin(MadeUpSounds.Stairs());
                room.Begin(MadeUpSounds.Tone(3000));
                Sound packed = MadeUpSounds.PackedStairs();
                room.Heard.Soon.Add(packed);
                yield return room.Pass(33);
                room.Leave();
                Assert.That(AudioSettings.Reset(AudioSettings.GetConfiguration()));
                room.Take();
                yield return room.Pass(20);
                yield return room.Listen(3);
                Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.EqualTo(5));
                Assert.That(room.Mixed.OnTheLeft(3000), Is.GreaterThan(MadeUpSounds.LOUDNESS / 2));

                // The first is over, and the packed one that was ready before is now heard.
                room.Heard.Sounds.RemoveAt(0);
                HeardSound stairs = room.Begin(packed);
                yield return room.PassUntilStairs();
                yield return room.Listen(5);
                Assert.That(MadeUpSounds.StairIn(room.Mixed), Is.EqualTo(MadeUpSounds.StairAt(stairs.At)).Within(1));
            }

            yield return new ExitPlayMode();
        }
    }
}
