using Overdue.Parties;

namespace Overdue.Shops
{
    /// <summary>
    /// The rules of quests, of what experience is worth, and of shops. The facts of a story are in the records that the
    /// caller hands in.
    /// </summary>
    public sealed class ShopSystem
    {
        public ShopSystem(IGameRecords records, IMembers members, IThings things)
        {
            Quests = new QuestRules(records, members);
            Shops = new ShopRules(records, things);
        }

        public IQuests Quests { get; }

        public IShops Shops { get; }
    }
}
