using Overdue.Parties;
using Overdue.Shops;

namespace Overdue.Tests
{
    /// <summary>The part with made-up data, and the only place that names its class.</summary>
    internal sealed class ShopsUnderTest
    {
        public ShopsUnderTest(IGameRecords records, MadeUpRules rules)
        {
            var made = new ShopSystem(records, rules, rules);
            Quests = made.Quests;
            Shops = made.Shops;
        }

        public IQuests Quests { get; }

        public IShops Shops { get; }
    }
}
