using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Making a shop, and what its two sides list: sections 5 and 6 of the spec.</summary>
    public sealed class ShopListTests : ShopTestBase
    {
        [Test]
        public void AShopSellsWhatWasAddedInThatOrder()
        {
            IShopVisit visit = Enter(("Wick", 100), ("lamp oil", 5), ("Wick", 20));

            Assert.That(Listed(visit.Shop.Things), Is.EqualTo(new[] { ("Wick", 120), ("Lamp Oil", 5) }));
            Assert.That(NamesOf(visit.Buying.Lines), Is.EqualTo(new[] { "Wick", "Lamp Oil" }));
            Assert.That(visit.Buying.Lines.Select(one => one.Count), Is.EqualTo(new[] { 120, 5 }));
        }

        [Test]
        public void WhatHasNoRecordIsNotAdded()
        {
            IShopVisit visit = Enter(("Wick", 1));

            Assert.That(Shops.Stock(Story.Shops, "Nothing Known", 5), Is.False);
            Assert.That(Listed(visit.Shop.Things), Is.EqualTo(new[] { ("Wick", 1) }));
        }

        [Test]
        public void TheFirstOfTwoShopsWithOneNameIsChosen()
        {
            Shops.Make(Story.Shops, "Corner Shop");
            Shops.Make(Story.Shops, "Corner Shop");

            Assert.That(Shops.Choose(Story.Shops, "Corner Shop"), Is.True);
            Assert.That(Story.Shops.All.Count, Is.EqualTo(2));
            Assert.That(Story.Shops.Active, Is.SameAs(Story.Shops.All[0]));
        }

        [TestCase("corner shop")]
        [TestCase("Nothing Known")]
        [TestCase(null)]
        public void AShopThatIsNotThereLeavesTheActiveOne(string name)
        {
            Shops.Make(Story.Shops, "Corner Shop");
            Shops.Choose(Story.Shops, "Corner Shop");

            Assert.That(Shops.Choose(Story.Shops, name), Is.False);
            Assert.That(Story.Shops.Active, Is.SameAs(Story.Shops.All[0]));
        }

        [Test]
        public void WithoutAnActiveShopNothingHappens()
        {
            Shops.Make(Story.Shops, "Corner Shop");

            Assert.That(Shops.Stock(Story.Shops, "Wick", 1), Is.False);
            Assert.That(Shops.Visit(Story), Is.Null);
            Shops.Leave(Story.Shops);
            Assert.That(Story.Shops.All.Count, Is.EqualTo(1));
            Assert.That(Story.Shops.All[0].Things, Is.Empty);
        }

        [Test]
        public void AShopIsGoneWhenItIsLeft()
        {
            Shops.Make(Story.Shops, "Harbour Shop");
            Enter(("Wick", 100));
            Shops.Leave(Story.Shops);

            Assert.That(Story.Shops.All.Select(one => one.Name), Is.EqualTo(new[] { "Harbour Shop" }));
            Assert.That(Story.Shops.Active, Is.Null);
        }

        [Test]
        public void AShopWithNothingToTradeIsNotEntered()
        {
            Rules.Give(Story.Party, "Letter");
            Assert.That(Enter(), Is.Null);

            Rules.Give(Story.Party, "Wick");
            IShopVisit visit = Shops.Visit(Story);
            Assert.That(visit.Buying.Lines, Is.Empty);
            Assert.That((visit.Buying.Selected, visit.Selling.Selected), Is.EqualTo((-1, 0)));
        }

        [Test]
        public void ThePartySellsWhatHasAPrice()
        {
            Rules.Give(Story.Party, "Wick", 7);
            Rules.Give(Story.Party, "Letter");
            Rules.Give(Story.Party, "Worthless Coin");
            Rules.Give(Story.Party, "Humming Box", 2);
            Story.Party.Things.Add(new Thing("Nothing Known"));
            Rho.Worn.Add(new Thing("Rusty Pistol"));

            Assert.That(
                Enter().Selling.Lines.Select(one => (one.Name, one.Count)),
                Is.EqualTo(new[] { ("Wick", 7), ("Humming Box", 1), ("Humming Box", 1) }));
        }

        [TestCase("Lamp Oil", 40, 25)]
        [TestCase("Wick", 5, 2)]
        [TestCase("Humming Box", 900, 0)]
        public void SellingBringsWhatTheRecordSaysOrHalf(string name, int buying, int selling)
        {
            Rules.Give(Story.Party, name);
            IShopVisit visit = Enter((name, 100));

            Assert.That((visit.Buying.Lines[0].Price, visit.Selling.Lines[0].Price), Is.EqualTo((buying, selling)));
        }

        [Test]
        public void ALineTellsAboutTheThing()
        {
            Rules.Give(Story.Party, "Lamp Oil");
            IShopVisit visit = Enter(("Wick", 100));

            Assert.That(visit.Buying.Lines[0].Description, Is.EqualTo("It burns."));
            Assert.That(visit.Selling.Lines[0].Description, Is.EqualTo("It is slippery."));
        }

        [Test]
        public void ALineCountsWhatEverybodyHas()
        {
            var paco = new Member("Paco");
            Story.Party.Others.Add(paco);
            Rho.Worn.Add(new Thing("Rusty Pistol"));
            paco.Worn.Add(new Thing("Rusty Pistol"));
            Rules.Give(Story.Party, "Rusty Pistol", 3);

            IShopVisit visit = Enter(("Rusty Pistol", 1), ("Wick", 1));
            Assert.That(visit.Buying.Lines.Select(one => one.Owned), Is.EqualTo(new[] { 5, 0 }));
            Assert.That(visit.Selling.Lines[0].Owned, Is.EqualTo(5));
        }

        private protected override void Fill()
        {
            Records.Add(
                RecordKind.Object, "Lamp Oil", "type", "item", "buy_value", "40", "sell_value", "25", "desc",
                "It is slippery.");
            Records.Add(RecordKind.Object, "Wick", "type", "item", "buy_value", "5", "desc", "It burns.");
            Records.Add(RecordKind.Object, "Letter", "type", "item", "desc", "It says nothing.");
            Records.Add(RecordKind.Object, "Worthless Coin", "type", "item", "buy_value", "0", "sell_value", "3");
            Records.Add(RecordKind.Object, "Rusty Pistol", "type", "weapon", "buy_value", "100", "classname", "gun");
            Records.Add(
                RecordKind.Mystech, "Humming Box", "type", "mystech", "buy_value", "900", "sell_value", "0",
                "classname", "box");
        }
    }
}
