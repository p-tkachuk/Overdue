using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>Says whether a thing or a skill would do something for somebody now.</summary>
    internal sealed class EffectUses
    {
        // The keys of its record, and the types of what can be used at all.
        private const string TYPE = "type";
        private const string ITEM = "item";
        private const string SKILL = "battleskill";
        private const string EFFECT = "effect";
        private const string USE = "use_sequence";
        private const string OWNER = "owner";

        private readonly IThings things;

        public EffectUses(IThings things)
        {
            this.things = things;
        }

        public bool IsOfUse(Fighter on, GameRecord thing)
        {
            if (!thing.Is(TYPE, ITEM) && !thing.Is(TYPE, SKILL))
            {
                return false;
            }

            if (!thing.Has(EFFECT))
            {
                return thing.Has(USE) && thing.Is(OWNER, on.Record.Name);
            }

            foreach (Effect effect in things.Effects(thing.Text(EFFECT)))
            {
                if (IsOfUse(on, effect.Name))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsOfUse(Fighter on, string effect)
        {
            if (EffectKinds.IsStatus(effect))
            {
                // The game offers what these two keep off all the same, whatever else is on him.
                return EffectGuards.KeepAllOff(on) || !EffectGuards.KeepThisOff(on, effect);
            }

            string cured = EffectKinds.CuredBy(effect);
            if (cured != null)
            {
                return on.Has(cured);
            }

            Member member = on.Member;
            return effect switch
            {
                EffectNames.ADD_HEALTH => !on.IsDead && member.Health < member.MostHealth,
                EffectNames.ADD_NRG => member.Nrg < member.MostNrg,
                EffectNames.HARM => !on.Has(EffectNames.INVULNERABLE),
                EffectNames.RESURRECT => on.IsDead,
                EffectNames.NRG => false,
                _ => true,
            };
        }
    }
}
