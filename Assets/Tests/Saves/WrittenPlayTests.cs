using System;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What somebody plays, as a save has it.</summary>
    internal sealed class WrittenPlayTests : WriteTestBase
    {
        [TestCase(ActKind.Once, 4)]
        [TestCase(ActKind.Loop, 5)]
        [TestCase(ActKind.Hold, 0x84)]
        public void WhatHeWasAskedForIsWritten(ActKind kind, int bits) =>
            Assert.That(Played(one => one.Ask(new Act("walk_c", kind))), Is.EqualTo((3, 2, 'c', bits, 0)));

        [Test]
        public void AFrameHasItsNumber() =>
            Assert.That(Played(one => one.Ask(new Act("talk_b", ActKind.Frame, frame: 300))), Is.EqualTo((3, 4, 'b', 0x104, 300)));

        [Test]
        public void AFrameOfTheWholeModelHasNoSequence() =>
            Assert.That(Played(one => one.Ask(new Act(null, ActKind.Frame, frame: 7))), Is.EqualTo((3, 0, 'a', 0x204, 7)));

        [Test]
        public void ABitIsTurnedOverEachTime() => Assert.That(
            Played(one => one.Ask(new Act("walk_c", ActKind.Loop)), one => one.Plays(1, 'a', 4, 9)), Is.EqualTo((1, 2, 'c', 5, 0)));

        [Test]
        public void OnlyWhatIsPlayedNowIsWritten() => Assert.That(Played(one =>
        {
            one.Ask(new Act("walk_c", ActKind.Once));
            one.Ask(new Act("talk_a", ActKind.Loop, false));
        }).Item3, Is.EqualTo('c'));

        [Test]
        public void WhenAllIsPlayedHeLoopsWhatIsHisOwn() => Assert.That(Played(one =>
        {
            one.Ask(new Act("walk_c", ActKind.Once));
            one.Finish();
        }, one => one.Whole(436, 'd' | 4 << 8)), Is.EqualTo((3, 4, 'd', 5, 0)));

        [Test]
        public void WhatHeStillPlaysStaysAsItIs()
        {
            byte[] crate = ChangedCrate(one =>
            {
                one.Animation.Clear();
                one.Animation.Ask(new Act("walk_c", ActKind.Once));
            }, one => one.Plays(2, 'c', 0x40, 12)).Bytes;

            Assert.That(crate, Is.EqualTo(Old));
        }

        [Test]
        public void AnotherFrameOfTheSameSequenceIsWritten() => Assert.That(Played(one =>
        {
            one.Clear();
            one.Ask(new Act("walk_c", ActKind.Frame, frame: 9));
        }, one => one.Plays(2, 'c', 0x104, 8)), Is.EqualTo((1, 2, 'c', 0x104, 9)));

        [Test]
        public void WhoIsNotAskedAnyMoreLosesTheBitAlone() =>
            Assert.That(Played(one => one.Clear(), one => one.Plays(2, 'c', 5, 0)), Is.EqualTo((2, 2, 'c', 5, 0)));

        [Test]
        public void ASequenceWithoutANumberIsNothing() =>
            Assert.That(Played(one => one.Ask(new Act("swim_a", ActKind.Loop)), one => one.Plays(2, 'c', 5, 0)),
                Is.EqualTo((2, 2, 'c', 5, 0)));

        [TestCase("talk_e", 'e', 4)]
        [TestCase("swim_a", 'b', 2)]
        public void WhatIsHisOwnIsWrittenIfItHasANumber(string own, char letter, int number)
        {
            UnpackedSave.SavedNumbers crate = ChangedCrate(one => one.Animation.Own = own, one => one.Whole(436, 'b' | 2 << 8));

            Assert.That(((char)crate.Byte(436), crate.Byte(437)), Is.EqualTo((letter, number)));
        }

        // The bits, the number, the letter, the bits of how, and the frame.
        private (int, int, char, int, int) Played(Action<Animation> change, Action<WrittenEntity> write = null)
        {
            UnpackedSave.SavedNumbers crate = ChangedCrate(one => change(one.Animation), write);
            return (crate.Byte(2124), crate.Byte(2125), (char)crate.Byte(2126), crate.Short(2128), crate.Short(2130));
        }
    }
}
