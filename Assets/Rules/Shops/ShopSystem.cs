using Overdue.Parties;
using Overdue.Settings;

namespace Overdue.Shops
{
    /// <summary>
    /// The rules of quests, of what experience is worth, and of shops. The facts of a story are in the records that the
    /// caller hands in.
    /// </summary>
    public sealed class ShopSystem
    {
        /// <param name="choices">They may change at any time.</param>
        public ShopSystem(IGameRecords records, IMembers members, IThings things, Choices choices)
        {
            Quests = new QuestRules(records, members, choices);
            Shops = new ShopRules(records, things);
        }

        public IQuests Quests { get; }

        public IShops Shops { get; }
    }
}
