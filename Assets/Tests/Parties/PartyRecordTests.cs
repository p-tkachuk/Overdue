using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The records of the contract by themselves.</summary>
    public sealed class PartyRecordTests
    {
        [TestCase(25, 25)]
        [TestCase(-1, 0)]
        [TestCase(700_000_000, 666_666_666)]
        public void MoneyHasItsLimits(int put, int money)
        {
            var party = new Party { Money = put };

            Assert.That(party.Money, Is.EqualTo(money));
        }

        [Test]
        public void ANewPartyHasNothing()
        {
            Party party = new Story().Party;

            Assert.That(party.Money, Is.EqualTo(0));
            Assert.That(party.Things, Is.Empty);
            Assert.That(party.Everybody, Is.Empty);
            Assert.That(party.At(0), Is.Null);
        }

        [Test]
        public void WhatIsWornIsOwnedToo()
        {
            var party = new Party();
            var one = new Member("One");
            var other = new Member("Other");
            party.Members.Add(one);
            party.Others.Add(other);
            party.Things.Add(new Thing("Ring", 2));
            party.Things.Add(new Thing("ring"));
            one.Worn.Add(new Thing("Ring"));
            other.Worn.Add(new Thing("Ring"));
            other.Worn.Add(new Thing("Rung"));

            Assert.That(party.Count("RING"), Is.EqualTo(3));
            Assert.That(party.Owned("RING"), Is.EqualTo(5));
            Assert.That(party.Carried("RING").Count, Is.EqualTo(2));
            Assert.That(party.Has("one"), Is.True);
            Assert.That(party.Has("other"), Is.False);
            Assert.That(party.Find("other"), Is.SameAs(other));
        }

        [Test]
        public void AValueOfAThingsOwnKeepsItsPlace()
        {
            var thing = new Thing("Ring");
            thing.Set(new OwnValue("one", 1));
            thing.Set(new OwnValue("two", 2.5f));
            thing.Set(new OwnValue("ONE", "text"));

            Assert.That(thing.Own.Count, Is.EqualTo(2));
            Assert.That(thing.Own[0].Kind, Is.EqualTo(OwnKind.Text));
            Assert.That(thing.Find("One").Text, Is.EqualTo("text"));
            Assert.That(thing.Find("two").Number, Is.EqualTo(2.5f));
            Assert.That(thing.Find("three"), Is.Null);
        }
    }
}
