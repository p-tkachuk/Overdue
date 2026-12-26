using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>A copy that does not have the tables.</summary>
    public sealed class MissingTableTests : MystechTestBase
    {
        [TestCase("Bugs", 0)]
        [TestCase("NodeColumns", 0)]
        [TestCase("NodeMultipliers", 255)]
        [TestCase("LineOrder", 0)]
        [TestCase("LineEnds", 24)]
        public void WithoutOneOfTheTablesNothingHappens(string table, int length)
        {
            var data = new MadeUpBugs();
            data.Tables[table] = data.Tables[table].Take(length).ToArray();
            Use(data);
            Thing crate = Carry(MadeUpBugs.CRATE);
            var bug = new BoxedBug(new Bug(MadeUpBugs.MOSS, RED));
            Story.Bugs.Of(MadeUpBugs.MOSS).Add(bug);

            Assert.That(Bugs.Kinds, Is.Empty);
            Assert.That(Bugs.KindOf("MossBug"), Is.Null);
            Assert.That(Devices.Look(crate), Is.Null);
            Assert.That(Devices.Put(Story, crate, Seat.InSlot(0, 0), bug), Is.EqualTo(Seating.NoDevice));
            Assert.That((Bugs.Multiplier(bug.Bug, 3), Bugs.Output(bug.Bug, 3)), Is.EqualTo((0f, 0)));
            Assert.That(Bugs.Lines(bug.Bug), Is.Empty);
            Assert.That(Bugs.Catch(Story, MadeUpBugs.FERN, 2, 0f), Is.False);
            Bugs.AddPetal(Story);
            Assert.That(Bugs.Feed(Story, bug), Is.Not.EqualTo(Feeding.Fed));
            Devices.AddInsides(Story);
            Assert.That(crate.Own, Is.Empty);
            Assert.That((BugsInTheBox(), Story.Bugs.Petals), Is.EqualTo((1, 1)));
        }

        [Test]
        public void ABoxIsStillReadAndWritten()
        {
            var data = new MadeUpBugs();
            data.Tables["Bugs"] = Array.Empty<byte>();
            Use(data);
            Story.Bugs.Of(MadeUpBugs.MOSS).Add(new BoxedBug(new Bug(MadeUpBugs.MOSS, RED), 8));
            var box = new BugBox();
            Bugs.Read(Bugs.Write(Story.Bugs), box);
            Assert.That(box.Of(MadeUpBugs.MOSS).Single().Device, Is.EqualTo(8));
            Assert.That(box.Of(MadeUpBugs.MOSS).Single().Bug.Nodes, Is.EqualTo(RED));
        }
    }
}
