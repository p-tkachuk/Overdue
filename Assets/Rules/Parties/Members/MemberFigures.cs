using System;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>Brings a member's figures in line with experience, gear and skills.</summary>
    internal sealed class MemberFigures
    {
        private const string ADD_NRG = "add_max_nrg";
        private const string ADD_SHIELDS = "add_max_shields";

        private const float HEALTH_OF_A_LEVEL = 100f;
        private const float LEAST_HEALTH = 1f;

        private readonly IGameRecords records;
        private readonly AttributeTable attributes;
        private readonly EffectTexts effects;

        public MemberFigures(IGameRecords records, AttributeTable attributes, EffectTexts effects)
        {
            this.records = records;
            this.attributes = attributes;
            this.effects = effects;
        }

        /// <summary>Keeps health and NRG within what a member can have.</summary>
        public static void Limit(Member member)
        {
            member.Health = Math.Max(LEAST_HEALTH, Math.Min(member.Health, member.MostHealth));
            member.Nrg = Limits.Between(member.Nrg, member.MostNrg);
        }

        public void WorkOut(Member member)
        {
            member.Level = Levels.At(member.Experience);
            member.Attributes = attributes.At(member.Name, member.Level);
            WorkOutHealth(member);
            WorkOutCell(member);
            member.MostBouge = member.Skills
                .Select(skill => records.Find(skill)?.Number(RecordWords.BOUGE_COST) ?? 0)
                .Aggregate(0f, Math.Max);
        }

        private static void WorkOutHealth(Member member)
        {
            float damage = Math.Max(0, member.MostHealth - member.Health);
            member.MostHealth = HEALTH_OF_A_LEVEL * member.Level;
            member.Health = Math.Max(LEAST_HEALTH, member.MostHealth - damage);
        }

        private void WorkOutCell(Member member)
        {
            float mostNrg = 0;
            float mostShields = 0;
            foreach (Effect effect in effects.Of(member))
            {
                if (effect.Name == ADD_NRG)
                {
                    mostNrg += effect.Amount;
                }
                else if (effect.Name == ADD_SHIELDS)
                {
                    mostShields += effect.Amount;
                }
            }

            member.MostNrg = Math.Max(0, mostNrg);
            member.MostShields = Math.Max(0, (int)mostShields);
            member.Nrg = Limits.Between(member.Nrg, member.MostNrg);
            member.Shields = Limits.Between(member.Shields, member.MostShields);
            member.NrgAtOnce = member.Worn.Select(worn => records.Find(worn.Name))
                .LastOrDefault(record => Slots.Of(record) == Slot.Shield)?.Whole(RecordWords.NRG_AT_ONCE) ?? 0;
        }
    }
}
