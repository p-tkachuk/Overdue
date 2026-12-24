using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Choosing and trading: section 7 of the spec.</summary>
    public sealed class ShopTradeTests : ShopTestBase
    {
        [Test]
        public void ChoosingGoesToTheLine()
        {
            IShopSide side = Enter(("Wick", 100), ("Lamp Oil", 100)).Buying;
            Assert.That(side.Selected, Is.EqualTo(0));

            side.Choose(1, 3);
            Assert.That(side.Selected, Is.EqualTo(1));
            Assert.That(ChosenOf(side), Is.EqualTo(new[] { 0, 3 }));

            side.Choose(0, 0);
            Assert.That(side.Selected, Is.EqualTo(0));
            Assert.That(ChosenOf(side), Is.EqualTo(new[] { 0, 3 }));
        }

        [TestCase(2)]
        [TestCase(-1)]
        public void ALineThatIsNotThereChangesNothing(int line)
        {
            IShopSide side = Enter(("Wick", 100), ("Lamp Oil", 100)).Buying;
            side.Choose(1, 3);

            side.Choose(line, 5);
            Assert.That(side.Selected, Is.EqualTo(1));
            Assert.That(ChosenOf(side), Is.EqualTo(new[] { 0, 3 }));
            Assert.That(side.CanChooseMore(line), Is.False);
        }

        [TestCase(-5, 0)]
        [TestCase(1, 1)]
        [TestCase(7, 1)]
        public void TheSelectedLineIsAlwaysOneOfTheList(int asked, int expected)
        {
            IShopSide side = Enter(("Wick", 100), ("Lamp Oil", 100)).Buying;

            side.Selected = asked;
            Assert.That(side.Selected, Is.EqualTo(expected));
        }

        [Test]
        public void AnEmptySideHasNoSelectedLine()
        {
            IShopSide side = Enter(("Wick", 100)).Selling;

            side.Selected = 0;
            side.Choose(0, 1);
            Assert.That(side.Selected, Is.EqualTo(-1));
            Assert.That((side.Total, side.CanTrade), Is.EqualTo((0, false)));
        }

        [TestCase("Wick", 5, 60, 60, true)]
        [TestCase("Wick", 5, 150, 99, false)]
        [TestCase("Wick", 1, 4, 1, false)]
        [TestCase("Wick", 5, -3, 0, true)]
        public void AShopSellsAsManyAsAskedForButOfTheOnlyOne(
            string name, int count, int change, int chosen, bool canHaveMore)
        {
            IShopSide side = Enter((name, count)).Buying;

            side.Choose(0, change);
            Assert.That(side.Lines[0].Chosen, Is.EqualTo(chosen));
            Assert.That(side.CanChooseMore(0), Is.EqualTo(canHaveMore));
        }

        [TestCase(7, 3, 3, true)]
        [TestCase(7, 60, 7, false)]
        [TestCase(120, 110, 99, false)]
        public void ThePartySellsNoMoreThanItHas(int count, int change, int chosen, bool canHaveMore)
        {
            Rules.Give(Story.Party, "Wick", count);
            IShopSide side = Enter().Selling;

            side.Choose(0, change);
            Assert.That(side.Lines[0].Chosen, Is.EqualTo(chosen));
            Assert.That(side.CanChooseMore(0), Is.EqualTo(canHaveMore));
        }

        [Test]
        public void ClearingLeavesTheOtherSide()
        {
            Rules.Give(Story.Party, "Wick", 9);
            IShopVisit visit = Enter(("Wick", 100), ("Lamp Oil", 100));
            visit.Buying.Choose(1, 2);
            visit.Selling.Choose(0, 4);
            Assert.That((visit.Buying.Total, visit.Selling.Total), Is.EqualTo((80, 8)));

            visit.Buying.Clear();
            Assert.That((visit.Buying.Total, visit.Selling.Total), Is.EqualTo((0, 8)));
            Assert.That(visit.Buying.Selected, Is.EqualTo(1));
        }

        [Test]
        public void ThePartyBuysWhatItHasChosen()
        {
            IShopVisit visit = Enter(("Wick", 100), ("Lamp Oil", 5), ("Rusty Pistol", 1));
            visit.Buying.Choose(0, 10);
            visit.Buying.Choose(1, 6);
            visit.Buying.Choose(2, 1);
            Assert.That(visit.Buying.Lines.Select(one => one.Cost), Is.EqualTo(new[] { 50, 240, 100 }));
            Assert.That(visit.Buying.Total, Is.EqualTo(390));
            Assert.That(visit.Buying.CanTrade, Is.True);

            visit.Buying.Trade();
            Assert.That(Story.Party.Money, Is.EqualTo(610));
            Assert.That(
                Listed(Story.Party.Things), Is.EqualTo(new[] { ("Wick", 10), ("Lamp Oil", 6), ("Rusty Pistol", 1) }));
            Assert.That(Listed(visit.Shop.Things), Is.EqualTo(new[] { ("Wick", 100), ("Lamp Oil", 5) }));
            Assert.That(NamesOf(visit.Buying.Lines), Is.EqualTo(new[] { "Wick", "Lamp Oil" }));
            Assert.That(visit.Buying.Lines.Select(one => one.Owned), Is.EqualTo(new[] { 10, 6 }));
            Assert.That(
                visit.Selling.Lines.Select(one => (one.Name, one.Count)),
                Is.EqualTo(new[] { ("Wick", 10), ("Lamp Oil", 6), ("Rusty Pistol", 1) }));
        }

        [Test]
        public void TheMoneyHasToBeEnoughForAll()
        {
            IShopVisit visit = Enter(("Wick", 100), ("Lamp Oil", 5));
            Story.Party.Money = 89;
            visit.Buying.Choose(0, 10);
            visit.Buying.Choose(1, 1);
            Assert.That(visit.Buying.CanTrade, Is.False);

            visit.Buying.Trade();
            Assert.That(Story.Party.Money, Is.EqualTo(89));
            Assert.That(Story.Party.Things, Is.Empty);
            Assert.That(ChosenOf(visit.Buying), Is.EqualTo(new[] { 10, 1 }));

            visit.Buying.Choose(0, -1);
            Assert.That(visit.Buying.CanTrade, Is.True);
        }

        [Test]
        public void ThePartySellsWhatItHasChosen()
        {
            Rules.Give(Story.Party, "Wick", 9);
            Rules.Give(Story.Party, "Lamp Oil", 2);
            IShopVisit visit = Enter(("Rusty Pistol", 1));
            visit.Selling.Choose(0, 4);
            visit.Selling.Choose(1, 2);

            visit.Selling.Trade();
            Assert.That(Story.Party.Money, Is.EqualTo(1058));
            Assert.That(Listed(Story.Party.Things), Is.EqualTo(new[] { ("Wick", 5) }));
            Assert.That(NamesOf(visit.Selling.Lines), Is.EqualTo(new[] { "Wick" }));
            Assert.That(Listed(visit.Shop.Things), Is.EqualTo(new[] { ("Rusty Pistol", 1) }));
        }

        [Test]
        public void TheDeviceOfTheLineIsSold()
        {
            Rules.Give(Story.Party, "Humming Box", 3);
            Thing first = Story.Party.Things[0];
            Thing last = Story.Party.Things[2];
            IShopVisit visit = Enter();
            visit.Selling.Choose(1, 1);

            visit.Selling.Trade();
            Assert.That(Story.Party.Things, Is.EqualTo(new[] { first, last }));
            Assert.That(Story.Party.Money, Is.EqualTo(1450));
        }

        [Test]
        public void ATradeEndsTheChoicesOnBothSides()
        {
            Rules.Give(Story.Party, "Wick", 9);
            IShopVisit visit = Enter(("Wick", 100), ("Lamp Oil", 100));
            visit.Selling.Choose(0, 4);
            visit.Buying.Choose(1, 2);

            visit.Buying.Trade();
            Assert.That(ChosenOf(visit.Buying), Is.EqualTo(new[] { 0, 0 }));
            Assert.That(ChosenOf(visit.Selling), Is.EqualTo(new[] { 0, 0 }));
            Assert.That((visit.Buying.CanTrade, visit.Selling.CanTrade), Is.EqualTo((false, false)));
        }

        [Test]
        public void AfterATradeASideStaysAtItsThing()
        {
            Rules.Give(Story.Party, "Wick", 1);
            Rules.Give(Story.Party, "Lamp Oil", 5);
            IShopVisit visit = Enter(("Wick", 1), ("Lamp Oil", 100), ("Rusty Pistol", 1));
            visit.Selling.Choose(0, 1);
            visit.Selling.Selected = 1;
            visit.Buying.Selected = 2;

            visit.Selling.Trade();
            Assert.That(visit.Selling.Lines[visit.Selling.Selected].Name, Is.EqualTo("Lamp Oil"));
            Assert.That(visit.Buying.Selected, Is.EqualTo(2));
        }

        [Test]
        public void AfterATradeASideWhoseThingIsGoneIsAtItsFirstLine()
        {
            IShopVisit visit = Enter(("Wick", 100), ("Lamp Oil", 100), ("Rusty Pistol", 1));
            visit.Buying.Choose(2, 1);

            visit.Buying.Trade();
            Assert.That(visit.Buying.Selected, Is.EqualTo(0));
        }

        [Test]
        public void OfSeveralLinesWithTheNameTheLastIsSelected()
        {
            Rules.Give(Story.Party, "Humming Box", 3);
            IShopVisit visit = Enter();
            visit.Selling.Choose(0, 1);

            visit.Selling.Trade();
            Assert.That(visit.Selling.Selected, Is.EqualTo(1));
        }

        [Test]
        public void TheMoneyHasAHighestAmount()
        {
            Rules.Give(Story.Party, "Wick", 9);
            IShopVisit visit = Enter();
            Story.Party.Money = Party.MOST_MONEY - 1;
            visit.Selling.Choose(0, 9);

            visit.Selling.Trade();
            Assert.That(Story.Party.Money, Is.EqualTo(Party.MOST_MONEY));
        }

        private protected override void Fill()
        {
            Records.Add(RecordKind.Object, "Lamp Oil", "type", "item", "buy_value", "40", "sell_value", "25");
            Records.Add(RecordKind.Object, "Wick", "type", "item", "buy_value", "5");
            Records.Add(RecordKind.Object, "Rusty Pistol", "type", "weapon", "buy_value", "100", "classname", "gun");
            Records.Add(
                RecordKind.Mystech, "Humming Box", "type", "mystech", "buy_value", "900", "classname", "box");
        }
    }
}
