using System.Linq;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>Finds with what somebody strikes.</summary>
    internal sealed class DeedWeapons
    {
        private readonly IThings things;
        private readonly IGameRecords records;

        public DeedWeapons(IThings things, IGameRecords records)
        {
            this.things = things;
            this.records = records;
        }

        /// <summary>
        /// The record of his weapon; null without one, and for all who are not like those of the party.
        /// </summary>
        public GameRecord Of(Fighter who) => DeedClass.IsCharacter(who)
            ? who.Member.Worn.Select(one => records.Find(one.Name))
                .FirstOrDefault(one => one != null && things.SlotOf(one) == Slot.Weapon)
            : null;
    }
}
