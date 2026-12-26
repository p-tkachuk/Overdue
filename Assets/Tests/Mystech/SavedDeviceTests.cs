using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What is inside a device, in a save.</summary>
    public sealed class SavedDeviceTests : MystechTestBase
    {
        private const int LENGTH = 268;
        private const int SLOTS = 42;
        private const int OPEN = 116;
        private const int COSTS = 164;
        private const int OUTPUTS = 212;

        [Test]
        public void AnInsideHasBugsSlotsAndFigures()
        {
            Thing crate = Carry(MadeUpBugs.RATTLING_CRATE);
            PutInSlot(crate, 1, 0, Have(MadeUpBugs.MOSS, RED));
            PutOnNode(crate, 1, Have(MadeUpBugs.SALT, GREEN));
            OwnValue inside = crate.Find(OwnValue.INSIDE);
            byte[] bytes = inside.Bytes;
            Assert.That((inside.Kind, bytes.Length), Is.EqualTo((OwnKind.Bytes, LENGTH)));
            Assert.That(bytes.Take(6), Is.EqualTo(new byte[] { 17, 0, 0, 0, 0, 0 }));
            Assert.That(bytes.Skip(6).Take(6), Is.EqualTo(new byte[] { 2, 9, 0, 1, 2, 0 }));
            Assert.That(bytes.Skip(SLOTS + 3 * 6).Take(6), Is.EqualTo(new byte[] { 0, 3, 64, 0, 2, 0 }));
            Assert.That(Wholes(bytes, OPEN), Is.EqualTo(new[] { 1, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0 }));
            Assert.That(Wholes(bytes, COSTS), Is.EqualTo(new[] { 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0 }));
            Assert.That(Wholes(bytes, OUTPUTS), Is.EqualTo(new[] { 0, 0, 0, 12, 0, 0, 0, 0, 0, 0, 0, 0 }));
            Assert.That(bytes.Skip(114).Take(2).Concat(bytes.Skip(260)), Is.All.EqualTo(0));
        }

        [Test]
        public void AnInsideOfASaveIsUnderstood()
        {
            Thing crate = Carry(MadeUpBugs.CRATE);
            byte[] bytes = Empty();
            new byte[] { 5, 9, 0, 1, 2, 0 }.CopyTo(bytes, 3 * 6);
            new byte[] { 15, 3, 0x55, 0, 2, 0 }.CopyTo(bytes, SLOTS + 11 * 6);
            bytes[OPEN + 11 * 4] = 1;
            crate.Set(new OwnValue(OwnValue.INSIDE, 5, bytes));
            Device device = Devices.Look(crate);
            Assert.That(device.OnNode(3), Is.EqualTo(new Bug(MadeUpBugs.SILT, GREEN)));
            Assert.That(device.Slot(3, 2).Bug, Is.EqualTo(new Bug(Bug.WILD, RED)));
            Assert.That((device.Slot(0, 0).IsOpen, device.Slot(3, 2).IsOpen), Is.EqualTo((false, true)));
        }

        [Test]
        public void BytesThatNobodyKnowsStay()
        {
            Thing crate = Carry(MadeUpBugs.CRATE);
            byte[] bytes = Empty();
            int[] unknown = { 114, 115, 260, 263, 264, 267 };
            unknown.ToList().ForEach(at => bytes[at] = (byte)(at % 100 + 1));
            crate.Set(new OwnValue(OwnValue.INSIDE, 5, bytes));
            Devices.SetOpen(Story, crate, 0, 0, true);
            PutInSlot(crate, 0, 0, Have(MadeUpBugs.MOSS, RED));
            byte[] after = crate.Find(OwnValue.INSIDE).Bytes;
            Assert.That(unknown.Select(at => (int)after[at]), Is.EqualTo(unknown.Select(at => at % 100 + 1)));
        }

        [Test]
        public void ABrokenInsideCountsAsNone()
        {
            Thing crate = Carry(MadeUpBugs.CRATE);
            byte[] ofAnUnknownKind = Empty();
            ofAnUnknownKind[SLOTS] = 16;
            foreach (OwnValue broken in new[]
            {
                new OwnValue(OwnValue.INSIDE, 5, new byte[LENGTH + 1]),
                new OwnValue(OwnValue.INSIDE, 5, ofAnUnknownKind),
                new OwnValue(OwnValue.INSIDE, "nonsense"),
            })
            {
                crate.Set(broken);
                Assert.That(Devices.Look(crate).Slot(0, 0).IsOpen, Is.True);
                Assert.That(InSlot(crate, 0, 0), Is.Null);
            }

            BoxedBug moss = Have(MadeUpBugs.MOSS, RED);
            PutInSlot(crate, 0, 0, moss);
            Assert.That(Devices.HolderOf(Story.Party, moss), Is.SameAs(crate));
        }

        private static byte[] Empty()
        {
            var bytes = new byte[LENGTH];
            for (int bug = 0; bug < 19; bug++)
            {
                bytes[bug * 6] = 17;
            }

            return bytes;
        }

        private static int[] Wholes(byte[] bytes, int from) =>
            Enumerable.Range(0, 12).Select(at => BitConverter.ToInt32(bytes, from + at * 4)).ToArray();
    }
}
