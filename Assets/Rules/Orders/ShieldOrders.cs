using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>The two commands on shields. They are about one character, in the party or not.</summary>
    internal sealed class ShieldOrders
    {
        private const string WHOSE = "Boots";

        private readonly IGameRecords records;
        private readonly IThings things;

        public ShieldOrders(IGameRecords records, IThings things)
        {
            this.records = records;
            this.things = things;
        }

        public void AddTo(StoryBook book)
        {
            book.Add("raiseshields", 0, (story, call) => Raise(story.Party.Find(WHOSE)));
            book.Add("removeshield", 0, (story, call) => TakeOff(story.Party, story.Party.Find(WHOSE)));
        }

        private void Raise(Member who)
        {
            if (who != null)
            {
                things.SetShields(who, who.MostShields);
            }
        }

        private void TakeOff(Party party, Member who)
        {
            Thing cell = who?.Worn.FirstOrDefault(IsCell);
            if (cell != null)
            {
                things.TakeOff(party, who, cell);
            }
        }

        private bool IsCell(Thing worn) =>
            records.Find(worn.Name) is GameRecord record && things.SlotOf(record) == Slot.Shield;
    }
}
