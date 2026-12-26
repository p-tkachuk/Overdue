using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The box in a save.</summary>
    public sealed class SavedBoxTests : MystechTestBase
    {
        private const int LENGTH = 1284;
        private const int DEVICES = 768;
        private const int PETALS = 1280;

        [Test]
        public void AnEmptyBoxHasFreePlacesOnly()
        {
            byte[] block = Bugs.Write(new BugBox());
            Assert.That(block, Has.Length.EqualTo(LENGTH));
            Assert.That(
                block, Is.EqualTo(Enumerable.Range(0, LENGTH).Select(at => at < DEVICES && at % 6 == 0 ? 17 : 0)));
        }

        [Test]
        public void ABugIsItsKindNodesLinesAndCount()
        {
            Have(MadeUpBugs.FERN, RED);
            Have(MadeUpBugs.FERN, GREEN);
            byte[] block = Bugs.Write(Story.Bugs);
            // The line from white to green is the one with the number 8, and that to red has the number 6.
            Assert.That(PlaceIn(block, 1, 0), Is.EqualTo(new byte[] { 1, 9, 0, 1, 2, 0 }));
            Assert.That(PlaceIn(block, 1, 1), Is.EqualTo(new byte[] { 1, 3, 64, 0, 2, 0 }));
            Assert.That(PlaceIn(block, 1, 2), Is.EqualTo(new byte[] { 17, 0, 0, 0, 0, 0 }));
        }

        [Test]
        public void AWildBugHasAllLinesAndTheCountOfItsOwnNodes()
        {
            Have(Bug.WILD, RED);
            Assert.That(PlaceIn(Bugs.Write(Story.Bugs), 15, 0), Is.EqualTo(new byte[] { 15, 3, 0x55, 0, 2, 0 }));
        }

        [Test]
        public void TheDevicesAndThePetalsStandBehindTheBugs()
        {
            Have(MadeUpBugs.SALT, RED).Device = -1_000_000;
            Have(MadeUpBugs.SALT, GREEN);
            Story.Bugs.Petals = 300;
            byte[] block = Bugs.Write(Story.Bugs);
            int second = DEVICES + (2 * BugBox.PLACES + 1) * 4;
            Assert.That(block.Skip(second).Take(4), Is.EqualTo(BitConverter.GetBytes(-1_000_000)));
            Assert.That(block.Skip(DEVICES).Count(one => one != 0), Is.EqualTo(4 + 2));
            Assert.That(BitConverter.ToInt32(block, PETALS), Is.EqualTo(300));
        }

        [Test]
        public void ABoxComesBackAsItWas()
        {
            Have(MadeUpBugs.MOSS, RED).Device = 12;
            Have(MadeUpBugs.MOSS, Nodes.Yellow | Nodes.Blue);
            Have(MadeUpBugs.TAR, Nodes.All).Device = -5;
            Have(Bug.WILD, GREEN);
            Story.Bugs.Petals = 4;
            var box = new BugBox();
            box.Of(MadeUpBugs.MOSS).Add(new BoxedBug(new Bug(MadeUpBugs.MOSS, Nodes.Cyan)));
            Bugs.Read(Bugs.Write(Story.Bugs), box);
            for (int kind = 0; kind < Bug.KINDS; kind++)
            {
                Assert.That(
                    box.Of(kind).Select(one => (one.Bug, one.Device)),
                    Is.EqualTo(Story.Bugs.Of(kind).Select(one => (one.Bug, one.Device))));
            }

            Assert.That(box.Petals, Is.EqualTo(4));
        }

        [TestCase(0, 16)]
        [TestCase(6, 255)]
        [TestCase(-1, 0)]
        public void ABrokenBlockIsRefusedAndTheBoxStays(int place, byte kind)
        {
            byte[] block = Bugs.Write(new BugBox());
            if (place < 0)
            {
                block = block.Take(LENGTH - 1).ToArray();
            }
            else
            {
                block[place] = kind;
            }

            BoxedBug moss = Have(MadeUpBugs.MOSS, RED);
            Assert.That(() => Bugs.Read(block, Story.Bugs), Throws.InstanceOf<InvalidDataException>());
            Assert.That(Story.Bugs.Of(MadeUpBugs.MOSS), Is.EqualTo(new[] { moss }));
        }

        private static byte[] PlaceIn(byte[] block, int kind, int place) =>
            block.Skip((kind * BugBox.PLACES + place) * 6).Take(6).ToArray();
    }
}
