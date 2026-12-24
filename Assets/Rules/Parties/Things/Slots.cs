using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>The places where a member wears things.</summary>
    internal static class Slots
    {
        public static readonly IReadOnlyList<Slot> ALL = new[] { Slot.Weapon, Slot.Mystech, Slot.Shield, Slot.Aux };

        /// <summary>Where a thing is worn; null for no record and for one that nobody can wear.</summary>
        public static Slot? Of(GameRecord thing) => thing?.Text(RecordWords.TYPE).ToLowerInvariant() switch
        {
            RecordWords.TYPE_WEAPON => Slot.Weapon,
            RecordWords.TYPE_MYSTECH => Slot.Mystech,
            RecordWords.TYPE_SHIELD => Slot.Shield,
            RecordWords.TYPE_AUX => Slot.Aux,
            _ => null,
        };

        /// <summary>How many things can be worn there at once.</summary>
        public static int PlacesOf(Slot slot) => slot == Slot.Aux ? 2 : 1;

        /// <summary>What a member wears there, in the order in which it was put on.</summary>
        public static IReadOnlyList<Thing> WornIn(this IGameRecords records, Slot slot, Member member) =>
            member.Worn.Where(one => Of(records.Find(one.Name)) == slot).ToArray();
    }
}
