using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>A new story with one character, and the rules of the part.</summary>
    public abstract class ShopTestBase
    {
        private ShopsUnderTest made;

        private protected MadeUpRecords Records { get; private set; }

        private protected MadeUpRules Rules { get; private set; }

        private protected IQuests Quests => Made.Quests;

        private protected IShops Shops => Made.Shops;

        private protected Story Story { get; private set; }

        private protected Member Rho { get; private set; }

        /// <summary>All as in the game, unless a test turns something on.</summary>
        private protected Choices Choices { get; private set; }

        // Made when a test first asks for it, so that it can add records before.
        private ShopsUnderTest Made => made ??= new ShopsUnderTest(Records, Rules, Choices);

        [SetUp]
        public void Make()
        {
            Records = new MadeUpRecords();
            Records.Add(RecordKind.Npc, "Rho", "classname", "npc_rho");
            Records.Add(RecordKind.Npc, "Paco", "classname", "npc_paco");
            Rules = new MadeUpRules(Records);
            made = null;
            Choices = new Choices();
            Story = new Story();
            Rho = new Member("Rho");
            Story.Party.Members.Add(Rho);
            Story.Party.Leader = Rho;
            Fill();
        }

        /// <summary>Adds the records that the tests go by.</summary>
        private protected virtual void Fill()
        {
        }

        /// <summary>A visit to a shop that has these things, in a party with money.</summary>
        private protected IShopVisit Enter(params (string Name, int Count)[] stock)
        {
            Story.Party.Money = 1000;
            Shops.Make(Story.Shops, "Corner Shop");
            Assert.That(Shops.Choose(Story.Shops, "Corner Shop"), Is.True);
            foreach ((string name, int count) in stock)
            {
                Assert.That(Shops.Stock(Story.Shops, name, count), Is.True);
            }

            return Shops.Visit(Story);
        }

        private protected static IEnumerable<string> NamesOf(IEnumerable<ShopLine> lines) =>
            lines.Select(one => one.Name);

        private protected static IEnumerable<(string, int)> Listed(IEnumerable<Thing> things) =>
            things.Select(one => (one.Name, one.Count));

        private protected static IEnumerable<int> ChosenOf(IShopSide side) => side.Lines.Select(one => one.Chosen);
    }
}
