using System.Linq;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>How members like things, compared with what they wear.</summary>
    internal sealed class Tastes
    {
        private readonly IGameRecords records;
        private readonly EffectTexts effects;

        public Tastes(IGameRecords records, EffectTexts effects)
        {
            this.records = records;
            this.effects = effects;
        }

        public Liking Of(Member member, GameRecord thing)
        {
            if (Gear.IsForAnother(member, thing))
            {
                return Liking.CannotWear;
            }

            if (thing.Is(RecordWords.TYPE, RecordWords.TYPE_ITEM))
            {
                return Liking.Better;
            }

            int more = WorthOf(thing).CompareTo(WorthOfWorn(member, Slots.Of(thing)));
            return more == 0 ? Liking.Same : more > 0 ? Liking.Better : Liking.Worse;
        }

        // The least of what is in the place; 0 when nothing is, or when there is no place for it.
        private double WorthOfWorn(Member member, Slot? slot) => slot == null
            ? 0
            : records.WornIn(slot.Value, member).Select(one => WorthOf(records.Find(one.Name)))
                .DefaultIfEmpty(0).Min();

        private double WorthOf(GameRecord thing)
        {
            double worth = Worth.Of(effects.Read(thing.Text(RecordWords.EFFECT)));
            return Slots.Of(thing) == Slot.Weapon
                ? worth + Worth.Of(effects.Read(thing.Text(RecordWords.DAMAGE)))
                : worth;
        }
    }
}
