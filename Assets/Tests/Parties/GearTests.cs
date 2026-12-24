using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What a member wears: section 7 of the spec, and the figures of section 4 that come with it.</summary>
    public sealed class GearTests : PartyTestBase
    {
        private Member rho;

        [SetUp]
        public void Meet() => rho = Join("Rho", 5);

        [TestCase("Copper Kettle", Slot.Weapon)]
        [TestCase("Humming Box", Slot.Mystech)]
        [TestCase("Small Cell", Slot.Shield)]
        [TestCase("Block Ring", Slot.Aux)]
        [TestCase("Ointment", null)]
        [TestCase("Doorman", null)]
        public void TheTypeSaysWhereAThingIsWorn(string name, Slot? slot)
        {
            Assert.That(Things.SlotOf(Records.Find(name)), Is.EqualTo(slot));
        }

        [TestCase("Copper Kettle", true)]
        [TestCase("Spoon", false)]
        [TestCase("Block Ring", true)]
        [TestCase("Ointment", false)]
        [TestCase("Tin Key", false)]
        public void SomeThingsAreForOneCharacter(string name, bool canWear)
        {
            Assert.That(Things.CanWear(rho, Records.Find(name)), Is.EqualTo(canWear));
        }

        [Test]
        public void OneOfAThingIsPutOn()
        {
            Things.Give(Party, "Block Ring", 3);

            Assert.That(Things.PutOn(Party, rho, Party.Things[0]), Is.True);
            Assert.That(Listed(Party.Things), Is.EqualTo(new[] { ("Block Ring", 2) }));
            Assert.That(Listed(rho.Worn), Is.EqualTo(new[] { ("Block Ring", 1) }));
            Assert.That(Party.Owned("block ring"), Is.EqualTo(3));
        }

        [Test]
        public void WhatIsNotCarriedOrNoGearIsNotPutOn()
        {
            Things.Give(Party, "Ointment");

            Assert.That(Things.PutOn(Party, rho, Party.Things[0]), Is.False);
            Assert.That(Things.PutOn(Party, rho, new Thing("Block Ring")), Is.False);
            Assert.That(Things.PutOn(Party, rho, null), Is.False);
            Assert.That(rho.Worn, Is.Empty);
            Assert.That(Party.Count("Ointment"), Is.EqualTo(1));
        }

        [Test]
        public void ADialogCanPutAnythingOnAnybody()
        {
            Things.Give(Party, "Spoon");

            Assert.That(Things.PutOn(Party, rho, Party.Things[0]), Is.True);
            Assert.That(Names(rho.Worn), Is.EqualTo(new[] { "Spoon" }));
        }

        [Test]
        public void WhatWasInThePlaceGoesBack()
        {
            Wear(rho, "Copper Kettle");
            Wear(rho, "Block Ring");
            Wear(rho, "Iron Kettle");

            Assert.That(Names(rho.Worn), Is.EqualTo(new[] { "Block Ring", "Iron Kettle" }));
            Assert.That(Names(Party.Things), Is.EqualTo(new[] { "Copper Kettle" }));
        }

        [Test]
        public void OfTwoAuxiliaryThingsTheLaterOneGoesBack()
        {
            Wear(rho, "Block Ring");
            Wear(rho, "Block Band");
            Assert.That(rho.Worn.Count, Is.EqualTo(2));

            Wear(rho, "Speed Ring");
            Assert.That(Names(rho.Worn), Is.EqualTo(new[] { "Block Ring", "Speed Ring" }));
            Assert.That(Names(Party.Things), Is.EqualTo(new[] { "Block Band" }));
        }

        [Test]
        public void ADeviceKeepsWhatIsInsideIt()
        {
            Things.Give(Party, "Humming Box", 2);
            Thing chosen = Party.Things[1];
            chosen.Set(new OwnValue(OwnValue.INSIDE, 9, new byte[] { 1, 2, 3 }));

            Things.PutOn(Party, rho, chosen);
            Assert.That(rho.Worn.Single().Find("mystech_host").Bytes, Is.EqualTo(new byte[] { 1, 2, 3 }));
            Things.TakeOff(Party, rho, rho.Worn.Single());
            Assert.That(rho.Worn, Is.Empty);
            Assert.That(Party.Things.Select(one => one.Own.Count), Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void WhatIsTakenOffGoesToTheOthersOfItsName()
        {
            Things.Give(Party, "Block Ring", 2);
            Things.PutOn(Party, rho, Party.Things[0]);

            Things.TakeOff(Party, rho, rho.Worn[0]);
            Assert.That(Listed(Party.Things), Is.EqualTo(new[] { ("Block Ring", 2) }));
        }

        [Test]
        public void WhatIsNotWornIsNotTakenOff()
        {
            Things.TakeOff(Party, rho, new Thing("Block Ring"));

            Assert.That(Party.Things, Is.Empty);
        }

        // ---- Shield cells

        [Test]
        public void ACellBringsNrgAndRoomForShields()
        {
            Wear(rho, "Small Cell");

            Assert.That(Cell(rho), Is.EqualTo((100f, 100f, 30, 0, 20)));
        }

        [Test]
        public void ACellCanBeWithoutShields()
        {
            Wear(rho, "Small Cell");
            Things.SetShields(rho, 15);

            Wear(rho, "Big Cell");
            Assert.That(Cell(rho), Is.EqualTo((400f, 400f, 80, 0, 0)));
        }

        [Test]
        public void ShieldsStayUpWhenACellTakesThePlaceOfAnother()
        {
            Things.Give(Party, "Small Cell", 2);
            Things.PutOn(Party, rho, Party.Things[0]);
            Things.AddNrg(rho, -60f);
            Things.SetShields(rho, 15);

            Assert.That(Cell(Things.With(rho, rho.Worn[0], Party.Things[0])), Is.EqualTo((100f, 100f, 30, 15, 20)));
            Things.PutOn(Party, rho, Party.Things[0]);
            Assert.That(Cell(rho), Is.EqualTo((100f, 100f, 30, 15, 20)));

            Things.TakeOff(Party, rho, rho.Worn[0]);
            Assert.That(Cell(rho), Is.EqualTo((0f, 0f, 0, 0, 0)));
        }

        [Test]
        public void ACellKeepsWhatIsLeftInIt()
        {
            Thing cell = Wear(rho, "Small Cell");
            Things.Give(Party, "Small Cell");
            Things.SetShields(rho, 15);
            Things.AddNrg(rho, -60f);

            Things.TakeOff(Party, rho, cell);
            Assert.That(Cell(rho), Is.EqualTo((0f, 0f, 0, 0, 0)));
            Assert.That(Listed(Party.Things), Is.EqualTo(new[] { ("Small Cell", 1), ("Small Cell", 1) }));
            Assert.That(Party.Things[1].Find(OwnValue.CHARGE).Whole, Is.EqualTo(40));

            Things.PutOn(Party, rho, Party.Things[1]);
            Assert.That(rho.Nrg, Is.EqualTo(40f));
            Assert.That(rho.Worn[0].Own, Is.Empty);
            Things.PutOn(Party, rho, Party.Things[0]);
            Assert.That(rho.Nrg, Is.EqualTo(100f));
        }

        [Test]
        public void ACellThatIsFilledUpIsLikeANewOne()
        {
            Thing cell = Wear(rho, "Small Cell");
            Things.AddNrg(rho, -60f);
            Things.TakeOff(Party, rho, cell);
            Things.PutOn(Party, rho, Party.Things[0]);
            Things.AddNrg(rho, 500f);

            Things.TakeOff(Party, rho, rho.Worn[0]);
            Things.Give(Party, "Small Cell");
            Assert.That(Party.Things.Single().Count, Is.EqualTo(2));
            Assert.That(Party.Things.Single().Own, Is.Empty);
        }

        [Test]
        public void OtherGearDoesNotTouchTheCell()
        {
            Wear(rho, "Small Cell");
            Things.AddNrg(rho, -60f);
            Things.SetShields(rho, 15);

            Wear(rho, "Block Ring");
            Members.SetLevel(rho, 9);
            Assert.That(Cell(rho), Is.EqualTo((40f, 100f, 30, 15, 20)));
        }

        [TestCase(12, 12)]
        [TestCase(500, 20)]
        [TestCase(-3, 0)]
        public void ShieldsStayBetweenNoneAndTheMost(int wanted, int shields)
        {
            Wear(rho, "Small Cell");

            Things.SetShields(rho, wanted);
            Assert.That(rho.Shields, Is.EqualTo(shields));
        }

        [Test]
        public void NrgStaysBetweenNoneAndTheMost()
        {
            Wear(rho, "Small Cell");

            Things.AddNrg(rho, -130f);
            Assert.That(rho.Nrg, Is.EqualTo(0f));
            Things.AddNrg(rho, 30f);
            Assert.That(rho.Nrg, Is.EqualTo(30f));
            Things.AddNrg(rho, 130f);
            Assert.That(rho.Nrg, Is.EqualTo(100f));
        }

        [Test]
        public void WithoutACellThereIsNeitherNrgNorShields()
        {
            Things.AddNrg(rho, 10f);
            Things.SetShields(rho, 10);

            Assert.That(Cell(rho), Is.EqualTo((0f, 0f, 0, 0, 0)));
        }

        // ---- Trying

        [Test]
        public void ATryShowsTheFiguresAndChangesNothing()
        {
            rho.Health = 450f;
            Thing ring = Wear(rho, "Block Ring");
            Things.Give(Party, "Small Cell", 2);

            Member tried = Things.With(rho, ring, Party.Things[0]);
            Assert.That(tried, Is.Not.SameAs(rho));
            Assert.That(Listed(tried.Worn), Is.EqualTo(new[] { ("Small Cell", 1) }));
            Assert.That(Cell(tried), Is.EqualTo((100f, 100f, 30, 0, 20)));
            Assert.That((tried.Name, tried.Level, tried.Health, tried.MostHealth), Is.EqualTo(("Rho", 5, 450f, 500f)));
            Assert.That(tried.Attributes, Is.EqualTo(rho.Attributes));

            Assert.That(rho.Worn, Is.EqualTo(new[] { ring }));
            Assert.That(rho.MostNrg, Is.EqualTo(0f));
            Assert.That(Listed(Party.Things), Is.EqualTo(new[] { ("Small Cell", 2) }));
        }

        [Test]
        public void ATryWithNothingChangedIsACopy()
        {
            Wear(rho, "Small Cell");
            Things.AddNrg(rho, -60f);
            Things.SetShields(rho, 15);
            rho.Skills.Add("Whistle");
            Members.WorkOut(rho);

            Member tried = Things.With(rho, null, null);
            Assert.That(Cell(tried), Is.EqualTo((40f, 100f, 30, 15, 20)));
            Assert.That(tried.Skills, Is.EqualTo(new[] { "Whistle" }));
            Assert.That(tried.MostBouge, Is.EqualTo(30f));
        }

        [Test]
        public void ATryIsACopyOfEverything()
        {
            Wear(rho, "Humming Box");
            Wear(rho, "Block Ring");
            Members.Learn(Party, "Whistle");
            rho.Worn[0].Set(new OwnValue(OwnValue.INSIDE, 7, new byte[] { 1 }));
            (rho.ToldLevel, rho.BodyBonus, rho.MindBonus, rho.Bouge) = (3, 4, 5, 6f);

            Member tried = Things.With(rho, rho.Worn[1], null);
            Assert.That(
                (tried.Experience, tried.ToldLevel, tried.BodyBonus, tried.MindBonus, tried.Bouge),
                Is.EqualTo((10000, 3, 4, 5, 6f)));
            Assert.That(tried.WorldSkills.Select(one => one.Name), Is.EqualTo(rho.WorldSkills.Select(one => one.Name)));
            Assert.That(tried.Worn.Single().Find(OwnValue.INSIDE).Whole, Is.EqualTo(7));
        }

        [Test]
        public void WhoChangesATryChangesNoMember()
        {
            Wear(rho, "Humming Box").Set(new OwnValue(OwnValue.INSIDE, 7, new byte[] { 1 }));
            Things.Give(Party, "Small Cell");
            Party.Things[0].Set(new OwnValue(OwnValue.CHARGE, 40));
            Members.Learn(Party, "Whistle");
            string before = Written(rho);

            Member tried = Things.With(rho, null, Party.Things[0]);
            Assert.That(tried.Nrg, Is.EqualTo(40f));
            (tried.ToldLevel, tried.BodyBonus, tried.MindBonus, tried.Health) = (9, 9, 9, 9f);
            tried.WorldSkills[0].Level = 9f;
            tried.Skills.Clear();
            foreach (Thing thing in tried.Worn)
            {
                thing.Count = 9;
                thing.Own.Clear();
            }

            tried.Worn.Clear();
            Assert.That(Written(rho), Is.EqualTo(before));
            Assert.That(Listed(Party.Things), Is.EqualTo(new[] { ("Small Cell", 1) }));
            Assert.That(Party.Things[0].Find(OwnValue.CHARGE).Whole, Is.EqualTo(40));
        }

        [Test]
        public void ADeviceIsTriedWithWhatIsInsideIt()
        {
            Things.Give(Party, "Humming Box");
            Party.Things[0].Set(new OwnValue(OwnValue.INSIDE, 7, new byte[] { 1 }));

            Thing tried = Things.With(rho, null, Party.Things[0]).Worn.Single();
            Assert.That(tried.Find(OwnValue.INSIDE).Whole, Is.EqualTo(7));
            tried.Own.Clear();
            Assert.That(Party.Things[0].Own.Count, Is.EqualTo(1));
        }

        private static string Written(Member member) => string.Join(
            ", ", member.ToldLevel, member.BodyBonus, member.MindBonus, member.Health, member.WorldSkills[0].Level,
            string.Join(" and ", member.Skills),
            string.Join(" and ", member.Worn.Select(one => $"{one.Count} {one.Name} with {one.Own.Count} of its own")));

        private static (float, float, int, int, int) Cell(Member member) =>
            (member.Nrg, member.MostNrg, member.NrgAtOnce, member.Shields, member.MostShields);
    }
}
