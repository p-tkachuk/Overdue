using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What the party carries: section 6 of the spec.</summary>
    public sealed class GoodsTests : PartyTestBase
    {
        [Test]
        public void ThingsOfOneNameGoTogether()
        {
            Assert.That(Things.Give(Party, "ointment", 2), Is.True);
            Assert.That(Things.Give(Party, "Tin Key"), Is.True);
            Assert.That(Things.Give(Party, "Ointment", 3), Is.True);

            Assert.That(Listed(Party.Things), Is.EqualTo(new[] { ("Ointment", 5), ("Tin Key", 1) }));
        }

        [Test]
        public void EachDeviceIsByItself()
        {
            Things.Give(Party, "Humming Box", 2);
            Things.Give(Party, "Humming Box");

            Assert.That(Listed(Party.Things), Is.EqualTo(Enumerable.Repeat(("Humming Box", 1), 3)));
            Assert.That(Party.Things.All(one => one.Own.Count == 0), Is.True);
        }

        [Test]
        public void NothingNewGoesToAThingWithValuesOfItsOwn()
        {
            Thing cell = Used("Small Cell", 40);
            Party.Things.Add(cell);

            Things.Give(Party, "Small Cell");
            Things.Give(Party, "Small Cell");
            Assert.That(Listed(Party.Things), Is.EqualTo(new[] { ("Small Cell", 1), ("Small Cell", 2) }));
            Assert.That(Party.Things[0], Is.SameAs(cell));
        }

        [TestCase("Nothing Known", 1, false)]
        [TestCase(null, 1, false)]
        [TestCase("Ointment", 0, true)]
        [TestCase("Ointment", -3, true)]
        public void NothingIsGiven(string name, int count, bool isKnown)
        {
            bool isGiven = Things.Give(Party, name, count);

            Assert.That(isKnown || !isGiven, Is.True);
            Assert.That(Party.Things, Is.Empty);
        }

        [Test]
        public void SomeOfAThingAreTaken()
        {
            Things.Give(Party, "Ointment", 5);

            Assert.That(Things.Take(Party, "OINTMENT", 2), Is.EqualTo(2));
            Assert.That(Party.Count("ointment"), Is.EqualTo(3));
        }

        [Test]
        public void NoMoreAreTakenThanThereAre()
        {
            Things.Give(Party, "Ointment", 2);
            Things.Give(Party, "Tin Key");

            Assert.That(Things.Take(Party, "Ointment", 9), Is.EqualTo(2));
            Assert.That(Things.Take(Party, "Ointment", 9), Is.EqualTo(0));
            Assert.That(Things.Take(Party, null), Is.EqualTo(0));
            Assert.That(Things.Take(Party, "Tin Key", -1), Is.EqualTo(0));
            Assert.That(Listed(Party.Things), Is.EqualTo(new[] { ("Tin Key", 1) }));
        }

        [Test]
        public void SeveralEntriesOfANameAreTakenFromTheFirstOn()
        {
            Things.Give(Party, "Humming Box", 3);
            Thing last = Party.Things[2];

            Assert.That(Things.Take(Party, "Humming Box", 2), Is.EqualTo(2));
            Assert.That(Party.Things, Is.EqualTo(new[] { last }));
        }

        [Test]
        public void TheShownNameIsTheGivenOneOrThatOfTheRecord()
        {
            var box = new Thing("Humming Box");
            Assert.That(Things.ShownName(box), Is.EqualTo("Box That Hums"));

            box.Set(new OwnValue(OwnValue.GIVEN_NAME, "My Box"));
            Assert.That(Things.ShownName(box), Is.EqualTo("My Box"));
            Assert.That(Things.ShownName(new Thing("Tin Key")), Is.EqualTo("Tin Key"));
            Assert.That(Things.ShownName(new Thing("Nothing Known")), Is.EqualTo("Nothing Known"));
        }

        [Test]
        public void ThingsAreSortedByTheShownName()
        {
            Things.Give(Party, "Tin Key");
            Things.Give(Party, "Humming Box", 3);
            Things.Give(Party, "Copper Kettle");
            Thing first = Party.Things[1];
            Thing named = Party.Things[2];
            Thing second = Party.Things[3];
            named.Set(new OwnValue(OwnValue.GIVEN_NAME, "a box"));

            Things.Sort(Party);
            Assert.That(
                Names(Party.Things),
                Is.EqualTo(new[] { "Humming Box", "Humming Box", "Humming Box", "Copper Kettle", "Tin Key" }));
            Assert.That(Party.Things.Take(3), Is.EqualTo(new[] { named, first, second }));
        }

        [Test]
        public void ShownNamesAreSortedByTheCodesOfTheirLetters()
        {
            string[] names = { "Pound", "P\u00F6tte", "pot-Lid", "Pot's", "Pot Lid", "Potter" };
            foreach (string name in names)
            {
                var box = new Thing("Humming Box");
                box.Set(new OwnValue(OwnValue.GIVEN_NAME, name));
                Party.Things.Add(box);
            }

            Things.Sort(Party);
            Assert.That(
                Party.Things.Select(Things.ShownName),
                Is.EqualTo(new[] { "Pot Lid", "Pot's", "pot-Lid", "Potter", "Pound", "P\u00F6tte" }));
        }

        [Test]
        public void AThingThatNoRecordHasStaysWhereItIs()
        {
            Party.Things.Add(new Thing("Nothing Known", 2));
            Member boots = Join("Boots");
            boots.Worn.Add(new Thing("Nothing Worn"));

            Things.Sort(Party);
            Members.WorkOut(boots);
            Things.WearBest(Party, boots, _ => 1f);
            Assert.That(Things.PutOn(Party, boots, Party.Things[0]), Is.False);
            Assert.That(Things.Use(Party, boots, "Nothing Known", out string entry), Is.False);
            Assert.That(entry, Is.Null);
            Assert.That(Things.EffectsOf(boots), Is.Empty);
            Assert.That(Listed(Party.Things), Is.EqualTo(new[] { ("Nothing Known", 2) }));
            Assert.That(boots.Worn.Count, Is.EqualTo(1));
        }

        private static Thing Used(string cell, int charge)
        {
            var thing = new Thing(cell);
            thing.Own.Add(new OwnValue(OwnValue.CHARGE, charge));
            return thing;
        }
    }
}
