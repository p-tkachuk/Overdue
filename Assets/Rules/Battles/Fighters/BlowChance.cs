using System;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>Works out how likely a blow lands.</summary>
    internal sealed class BlowChance
    {
        // What it is between two who are as good as usual.
        private const float PARTY = 0.9f;
        private const float OTHERS = 0.6f;

        // Its limits, before anything but skill and levels counts.
        private const float LEAST_OF_PARTY = 0.3f;
        private const float LEAST_OF_OTHERS = 0.4f;
        private const float MOST = 2f;

        // The keys of a record: for the blows of its own, and for those of others at it.
        private const string LEAST_TO_HIT = "tohit_min";
        private const string MOST_TO_HIT = "tohit_max";
        private const string FACTOR_TO_BE_HIT = "tobehit_multiplier";
        private const string LEAST_TO_BE_HIT = "tobehit_min";

        private const float HUNDRED = 100f;

        private readonly UsualFigures usual;

        public BlowChance(UsualFigures usual)
        {
            this.usual = usual;
        }

        /// <summary>From 0 to 1.</summary>
        public float Of(Fighter by, Fighter at, Blow blow)
        {
            if (OnFighter.Has(at, BlowWords.FROZEN) || OnFighter.Has(at, BlowWords.FURY))
            {
                return 1f;
            }

            float chance = OnFighter.Has(by, BlowWords.FURY) ? 1f : OfStriker(by, at) * blow.ChanceFactor;
            GameRecord record = at.Record;
            chance *= record.Number(FACTOR_TO_BE_HIT, 1f);
            if (record.Has(LEAST_TO_BE_HIT))
            {
                chance = Math.Max(chance, record.Number(LEAST_TO_BE_HIT));
            }

            if (OnFighter.Has(at, BlowWords.HIDES))
            {
                chance /= 2f;
            }

            return Math.Min(chance, 1f);
        }

        // What he can by himself against the other. It can be more than 1.
        private float OfStriker(Fighter by, Fighter at)
        {
            bool isParty = by.Side == Side.Party;
            float chance = isParty ? PARTY : OTHERS * LevelCurves.Odds(by, at);
            chance *= (HUNDRED + usual.BeatEdge(by) - usual.BlockEdge(at)) / HUNDRED;
            chance = Math.Min(Math.Max(chance, isParty ? LEAST_OF_PARTY : LEAST_OF_OTHERS), MOST);

            GameRecord record = by.Record;
            if (record.Has(LEAST_TO_HIT))
            {
                chance = Math.Max(chance, record.Number(LEAST_TO_HIT));
            }

            return record.Has(MOST_TO_HIT) ? Math.Min(chance, record.Number(MOST_TO_HIT)) : chance;
        }
    }
}
