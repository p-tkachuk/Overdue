using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What a thing is worth, and to whom: sections 8 and 9 of the spec.</summary>
    public sealed class BestGearTests : PartyTestBase
    {
        private const string MORE = @"
#object Far Kettle
{
	type string ""weapon""
	damage string ""tohit=10;hp=200.0""
	range_damage string ""tohit=10;hp=900.0""
}
#object Near Kettle
{
	type string ""weapon""
	damage string ""tohit=10;hp=250.0""
}
#object Long Kettle
{
	type string ""weapon""
	damage string ""tohit=10;hp=200.0""
	range_damage string ""tohit=10;hp=950.0""
}
#object Odd Kettle
{
	type string ""weapon""
	effect string ""doubling=5000""
	damage string ""tohit=10;hp=100.0""
}
#object Even Kettle
{
	type string ""weapon""
	effect string ""add_block=1""
	damage string ""tohit=10;hp=100.0""
}
#object Round Kettle
{
	type string ""weapon""
	damage string ""tohit=10;hp=300.0""
	range_damage string ""tohit=10;hp=900.0""
}
#object Square Kettle
{
	type string ""weapon""
	damage string ""tohit=10;hp=400.0""
}
#object Flat Kettle
{
	type string ""weapon""
	damage string ""tohit=10;hp=600.0""
	range_damage string ""tohit=10;hp=100.0""
}
#object Block Clasp
{
	type string ""aux""
	effect string ""add_block=20""
}
#object Twice Ring
{
	type string ""aux""
	effect string ""add_block=5;doubling=5000""
}
#object Plain Cell
{
	type string ""shield""
	effect string ""add_max_nrg=110""
}
#object Rich Cell
{
	type string ""shield""
	effect string ""add_max_nrg=120;add_max_shields=20""
}
#object Even Cell
{
	type string ""shield""
	effect string ""add_max_nrg=50;add_max_shields=50""
}
#object Good Box
{
	type string ""mystech""
}
#object Bad Box
{
	type string ""mystech""
}
";

        private Member rho;

        [SetUp]
        public void Meet()
        {
            Use(new MadeUpData(MadeUpData.RECORDS + MORE));
            rho = Join("Rho", 5);
        }

        // ---- The best gear

        [Test]
        public void TheBestOfEachPlaceIsPutOn()
        {
            Give("Copper Kettle", "Iron Kettle", "Spoon", "Small Cell", "Big Cell");
            Give("Block Ring", "Speed Ring", "Block Band");

            Best();
            Assert.That(
                Names(rho.Worn), Is.EquivalentTo(new[] { "Iron Kettle", "Big Cell", "Speed Ring", "Block Band" }));
            Assert.That(
                Names(Party.Things), Is.EquivalentTo(new[] { "Copper Kettle", "Spoon", "Small Cell", "Block Ring" }));
            Assert.That(rho.Nrg, Is.EqualTo(400f));
        }

        [Test]
        public void WhatIsWornStaysWhenNothingIsBetter()
        {
            Thing worn = Wear(rho, "Iron Kettle");
            Give("Iron Kettle", "Copper Kettle");

            Best();
            Assert.That(rho.Worn, Is.EqualTo(new[] { worn }));
        }

        [TestCase("Block Ring", "Speed Ring")]
        [TestCase("Speed Ring", "Block Ring")]
        public void TheLesserOfTwoAuxiliaryThingsIsReplaced(string first, string second)
        {
            Wear(rho, first);
            Wear(rho, second);
            Give("Block Band");

            Best();
            Assert.That(Names(rho.Worn), Is.EquivalentTo(new[] { "Speed Ring", "Block Band" }));
        }

        [Test]
        public void OfThingsThatAreWorthTheSameTheFirstByNameIsPutOn()
        {
            Give("Speed Ring", "Block Clasp", "Block Band");

            Best();
            Assert.That(Names(rho.Worn), Is.EquivalentTo(new[] { "Speed Ring", "Block Band" }));
        }

        [Test]
        public void AWornThingStaysWhenAnotherIsWorthTheSame()
        {
            Wear(rho, "Block Clasp");
            Wear(rho, "Speed Ring");
            Give("Block Band");

            Best();
            Assert.That(Names(rho.Worn), Is.EquivalentTo(new[] { "Speed Ring", "Block Clasp" }));
        }

        [Test]
        public void TwoOfOneNameCanBeWorn()
        {
            Give("Block Ring");
            Things.Give(Party, "Speed Ring", 3);

            Best();
            Assert.That(Names(rho.Worn), Is.EqualTo(new[] { "Speed Ring", "Speed Ring" }));
            Assert.That(Party.Count("Speed Ring"), Is.EqualTo(1));
        }

        [TestCase("Far Kettle", "Near Kettle", "Near Kettle")] // Only damage counts, as one has no range.
        [TestCase("Near Kettle", "Far Kettle", "Near Kettle")]
        [TestCase("Far Kettle", "Long Kettle", "Long Kettle")]
        [TestCase("Even Kettle", "Odd Kettle", "Even Kettle")] // Doubling counts nothing.
        [TestCase("Odd Kettle", "Even Kettle", "Even Kettle")]
        [TestCase("Plain Cell", "Rich Cell", "Plain Cell")] // Room for shields counts against a cell.
        [TestCase("Rich Cell", "Plain Cell", "Plain Cell")]
        public void TwoAreComparedByWhatBothHave(string worn, string carried, string best)
        {
            Wear(rho, worn);
            Give(carried);

            Best();
            Assert.That(Names(rho.Worn), Is.EqualTo(new[] { best }));
        }

        [Test]
        public void DoublingCountsNothing()
        {
            Wear(rho, "Block Ring");
            Wear(rho, "Twice Ring");
            Give("Block Band");

            Best();
            Assert.That(Names(rho.Worn), Is.EquivalentTo(new[] { "Block Ring", "Block Band" }));
        }

        [TestCase("Round Kettle", "Square Kettle", "Flat Kettle")] // Each is worth less than the next.
        [TestCase("Flat Kettle", "Square Kettle", "Round Kettle")]
        [TestCase("Square Kettle", "Flat Kettle", "Round Kettle")]
        public void OfThreeInACircleAnyIsPutOn(string worn, string first, string second)
        {
            Wear(rho, worn);
            Give("Copper Kettle", first, second);

            Best();
            Assert.That(new[] { worn, first, second }, Has.Member(rho.Worn.Single().Name));
            Assert.That(Party.Things.Count, Is.EqualTo(3));
        }

        [Test]
        public void OfDevicesTheInsideCounts()
        {
            Wear(rho, "Humming Box");
            Give("Bad Box", "Good Box", "Good Box");
            Thing best = Party.Things[1];

            Things.WearBest(Party, rho, one => one == best ? 9f : one.Name == "Bad Box" ? (float?)null : 5f);
            Assert.That(Names(rho.Worn), Is.EqualTo(new[] { "Good Box" }));
            Assert.That(Names(Party.Things), Is.EquivalentTo(new[] { "Bad Box", "Good Box", "Humming Box" }));
        }

        [Test]
        public void ADeviceThatIsNotToBePutOnIsLeft()
        {
            Give("Bad Box");

            Things.WearBest(Party, rho, _ => null);
            Assert.That(rho.Worn, Is.Empty);
        }

        [TestCase(0f, "Humming Box")]
        [TestCase(1f, "Good Box")]
        public void AWornDeviceOfNoUseCountsAsNothing(float worth, string best)
        {
            Wear(rho, "Humming Box");
            Give("Good Box");

            Things.WearBest(Party, rho, one => one.Name == "Good Box" ? worth : (float?)null);
            Assert.That(Names(rho.Worn), Is.EqualTo(new[] { best }));
        }

        // ---- How a member likes a thing

        [TestCase("Iron Kettle", Liking.Better)]
        [TestCase("Copper Kettle", Liking.Better)]
        [TestCase("Spoon", Liking.CannotWear)]
        [TestCase("Ointment", Liking.Better)]
        [TestCase("Small Cell", Liking.Better)]
        [TestCase("Even Cell", Liking.Same)]
        [TestCase("Good Box", Liking.Same)]
        [TestCase("Tin Key", Liking.Same)]
        public void AThingIsComparedWithNothing(string name, Liking liking)
        {
            Assert.That(Things.Likes(rho, Records.Find(name)), Is.EqualTo(liking));
        }

        [TestCase("Copper Kettle", Liking.Worse)]
        [TestCase("Iron Kettle", Liking.Same)]
        [TestCase("Far Kettle", Liking.Worse)] // The range does not count.
        [TestCase("Big Cell", Liking.Better)]
        [TestCase("Small Cell", Liking.Worse)]
        [TestCase("Ointment", Liking.Better)]
        public void AThingIsComparedWithWhatIsWorn(string name, Liking liking)
        {
            Wear(rho, "Iron Kettle");
            Wear(rho, "Plain Cell");

            Assert.That(Things.Likes(rho, Records.Find(name)), Is.EqualTo(liking));
        }

        [TestCase("Speed Ring", Liking.Better)]
        [TestCase("Block Band", Liking.Same)]
        [TestCase("Block Ring", Liking.Worse)]
        public void AFreePlaceDoesNotCountBesideAnAuxiliaryThing(string name, Liking liking)
        {
            Wear(rho, "Block Band");

            Assert.That(Things.Likes(rho, Records.Find(name)), Is.EqualTo(liking));
        }

        [TestCase("Block Ring", "Speed Ring")]
        [TestCase("Speed Ring", "Block Ring")]
        public void OfTwoAuxiliaryThingsTheLesserOneCounts(string first, string second)
        {
            Wear(rho, first);
            Wear(rho, second);

            Assert.That(Things.Likes(rho, Records.Find("Block Band")), Is.EqualTo(Liking.Better));
            Assert.That(Things.Likes(rho, Records.Find("Block Ring")), Is.EqualTo(Liking.Same));
            Assert.That(Things.Likes(rho, Records.Find("Twice Ring")), Is.EqualTo(Liking.Worse));
        }

        private void Best() => Things.WearBest(Party, rho, _ => 0f);

        private void Give(params string[] names)
        {
            foreach (string name in names)
            {
                Assert.That(Things.Give(Party, name), Is.True);
            }
        }
    }
}
