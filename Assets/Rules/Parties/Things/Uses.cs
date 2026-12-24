using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>What things do when they are used outside of battles.</summary>
    internal sealed class Uses
    {
        private const string ADD_HEALTH = "add_hp";
        private const string ADD_NRG = "add_nrg";

        private readonly IGameRecords records;
        private readonly EffectTexts effects;
        private readonly Goods goods;

        public Uses(IGameRecords records, EffectTexts effects, Goods goods)
        {
            this.records = records;
            this.effects = effects;
            this.goods = goods;
        }

        public Usability Of(Member member, GameRecord thing)
        {
            if (!thing.Is(RecordWords.TYPE, RecordWords.TYPE_ITEM)
                || thing.Is(RecordWords.USE_TARGET, RecordWords.TARGET_MONSTER)
                || thing.Is(RecordWords.USE_CONTEXT, RecordWords.CONTEXT_BATTLE))
            {
                return Usability.Never;
            }

            if (thing.Says(RecordWords.EFFECT))
            {
                return effects.Read(thing.Text(RecordWords.EFFECT)).Any(one => Works(member, one))
                    ? Usability.Now
                    : Usability.NotNow;
            }

            return thing.Says(RecordWords.USE_SEQUENCE) && thing.Is(RecordWords.OWNER, member.Name)
                ? Usability.Now
                : Usability.Never;
        }

        /// <param name="entry">The entry of a dialog that the caller has to run; null for none.</param>
        public bool Use(Party party, Member member, string name, out string entry)
        {
            entry = null;
            GameRecord thing = records.Find(name);
            if (thing == null || !Goods.IsCarried(party, name) || Of(member, thing) != Usability.Now)
            {
                return false;
            }

            if (thing.Says(RecordWords.EFFECT))
            {
                Affect(member, effects.Read(thing.Text(RecordWords.EFFECT)));
            }
            else
            {
                entry = thing.Text(RecordWords.USE_SEQUENCE);
            }

            goods.Take(party, name, 1);
            return true;
        }

        /// <returns>Whether anything has changed.</returns>
        public static bool Affect(Member member, IEnumerable<Effect> effects)
        {
            bool isChanged = false;
            foreach (Effect effect in effects.Where(one => Works(member, one)))
            {
                if (effect.Name == ADD_HEALTH)
                {
                    member.Health = Limits.Between(member.Health + effect.Amount, member.MostHealth);
                }
                else
                {
                    AddNrg(member, effect.Amount);
                }

                isChanged = true;
            }

            return isChanged;
        }

        public static void AddNrg(Member member, float amount) =>
            member.Nrg = Limits.Between(member.Nrg + amount, member.MostNrg);

        // Whether an effect does something for a member as he is now.
        private static bool Works(Member member, Effect effect) => effect.Amount > 0 && effect.Name switch
        {
            ADD_HEALTH => member.Health > 0 && member.Health < member.MostHealth,
            ADD_NRG => member.Nrg < member.MostNrg,
            _ => false,
        };
    }
}
