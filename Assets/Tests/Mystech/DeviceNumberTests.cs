using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>How bugs and devices know each other, and what else a thing has.</summary>
    public sealed class DeviceNumberTests : MystechTestBase
    {
        [Test]
        public void EachDeviceHasANumberOfItsOwn()
        {
            var member = new Member("Ada");
            Story.Party.Members.Add(member);
            Thing worn = Wear(MadeUpBugs.CRATE, member);
            Thing first = Carry(MadeUpBugs.CRATE);
            Thing second = Carry(MadeUpBugs.CRATE);
            BoxedBug[] bugs = { Have(MadeUpBugs.MOSS, RED), Have(MadeUpBugs.FERN, RED), Have(MadeUpBugs.SALT, RED) };
            PutInSlot(worn, 0, 0, bugs[0]);
            PutInSlot(first, 0, 0, bugs[1]);
            PutInSlot(second, 0, 0, bugs[2]);
            Assert.That(bugs.Select(one => one.Device).Distinct().Count(), Is.EqualTo(3));
            Assert.That(
                bugs.Select(one => Devices.HolderOf(Story.Party, one)), Is.EqualTo(new[] { worn, first, second }));
        }

        [Test]
        public void ABugOfASoldDeviceIsFree()
        {
            Thing sold = Carry(MadeUpBugs.CRATE);
            BoxedBug moss = Have(MadeUpBugs.MOSS, RED);
            PutInSlot(sold, 0, 0, moss);
            Story.Party.Things.Remove(sold);
            Assert.That(Devices.HolderOf(Story.Party, moss), Is.Null);

            Thing next = Carry(MadeUpBugs.RACK);
            BoxedBug fern = Have(MadeUpBugs.FERN, RED);
            PutInSlot(next, 0, 0, fern);
            Assert.That(Devices.HolderOf(Story.Party, moss), Is.Null);
            PutInSlot(next, 0, 1, moss);
            Assert.That(Devices.HolderOf(Story.Party, moss), Is.SameAs(next));
        }

        [Test]
        public void ABugOfASoldDeviceIsFreeInASave()
        {
            Thing sold = Carry(MadeUpBugs.RACK);
            Thing kept = Carry(MadeUpBugs.CRATE);
            BoxedBug moss = Have(MadeUpBugs.MOSS, RED);
            BoxedBug fern = Have(MadeUpBugs.FERN, RED);
            BoxedBug salt = Have(MadeUpBugs.SALT, RED);
            PutInSlot(sold, 0, 0, moss);
            PutInSlot(sold, 1, 0, fern);
            PutInSlot(kept, 0, 0, salt);
            Story.Party.Things.Remove(sold);
            Assert.That(Devices.Free(Story, fern), Is.False);
            Devices.AddInsides(Story);
            AreFree(moss);
            Assert.That(Devices.HolderOf(Story.Party, salt), Is.SameAs(kept));
        }

        [Test]
        public void ManyDevicesHaveNumbersOfTheirOwn()
        {
            Thing[] crates = Enumerable.Range(0, 9).Select(_ => Carry(MadeUpBugs.CRATE)).ToArray();
            Devices.AddInsides(Story);
            Assert.That(crates.Select(one => one.Find(OwnValue.INSIDE).Whole), Is.Unique);
        }

        [Test]
        public void TheOtherValuesOfAThingStay()
        {
            Thing crate = Carry(MadeUpBugs.CRATE);
            crate.Set(new OwnValue("dent", 3));
            crate.Set(new OwnValue(OwnValue.INSIDE, 77, new byte[268].Select((_, at) => Empty(at)).ToArray()));
            crate.Set(new OwnValue(OwnValue.GIVEN_NAME, "Old Faithful"));
            Devices.SetOpen(Story, crate, 0, 0, true);
            BoxedBug moss = Have(MadeUpBugs.MOSS, RED);
            PutInSlot(crate, 0, 0, moss);
            Assert.That(
                crate.Own.Select(one => one.Key),
                Is.EqualTo(new[] { "dent", OwnValue.INSIDE, OwnValue.GIVEN_NAME }));
            Assert.That((crate.Find(OwnValue.INSIDE).Whole, moss.Device), Is.EqualTo((77, 77)));
        }

        [Test]
        public void ACopyOfADeviceStaysAsItWas()
        {
            Thing crate = Carry(MadeUpBugs.CRATE);
            BoxedBug moss = Have(MadeUpBugs.MOSS, RED);
            PutInSlot(crate, 0, 0, moss);
            var copy = new Thing(crate.Name);
            copy.Set(crate.Find(OwnValue.INSIDE));
            Devices.Free(Story, moss);
            Assert.That(InSlot(copy, 0, 0), Is.EqualTo(moss.Bug));
        }

        [Test]
        public void EveryDeviceHasAnInsideForASave()
        {
            var member = new Member("Ada");
            Story.Party.Others.Add(member);
            Thing worn = Wear(MadeUpBugs.RACK, member);
            Thing carried = Carry(MadeUpBugs.SEALED_CRATE);
            Thing used = Carry(MadeUpBugs.CRATE);
            Thing kettle = Carry(MadeUpBugs.KETTLE);
            BoxedBug moss = Have(MadeUpBugs.MOSS, RED);
            PutInSlot(used, 0, 0, moss);
            int number = moss.Device;

            Devices.AddInsides(Story);
            int[] numbers = new[] { worn, carried, used }.Select(one => one.Find(OwnValue.INSIDE).Whole).ToArray();
            Assert.That(numbers.Distinct().Count(), Is.EqualTo(3));
            Assert.That(numbers, Has.None.EqualTo(0));
            Assert.That(numbers[2], Is.EqualTo(number));
            Assert.That(kettle.Own, Is.Empty);
            Assert.That(OnNode(carried, 3), Is.EqualTo(new Bug(MadeUpBugs.FERN, Nodes.All)));
        }

        // Where the kinds of the 19 bugs stand, there is none.
        private static byte Empty(int at) => (byte)(at < 19 * 6 && at % 6 == 0 ? 17 : 0);
    }
}
