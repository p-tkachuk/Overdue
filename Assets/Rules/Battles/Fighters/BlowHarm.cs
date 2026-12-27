using Overdue.Chance;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>Works out what a blow does that lands.</summary>
    internal sealed class BlowHarm
    {
        // How much more than the least it can be, by the dice.
        private const float BY_CHANCE = 0.15f;

        // The keys of a record: for the blows of its own, and for those of others at it.
        private const string FACTOR = "dmg_multiplier";
        private const string FACTOR_WHEN_HIT = "hurt_beat";

        private const float IN_FURY = 1.5f;
        private const float BEHIND_SCREEN = 0.5f;
        private const float WHO_REELS = 2f;
        private const float HUNDRED = 100f;

        private readonly UsualFigures usual;
        private readonly WeaponWorth weapons;
        private readonly Dice dice;

        public BlowHarm(UsualFigures usual, WeaponWorth weapons, Dice dice)
        {
            this.usual = usual;
            this.weapons = weapons;
            this.dice = dice;
        }

        /// <summary>Throws the dice once. What the blow itself carries does not count.</summary>
        public float Draw(Story story, Fighter by, Fighter at, Blow blow)
        {
            double harm = by.Side == Side.Party
                ? LevelCurves.PartyHarm(by.Member.Level)
                : LevelCurves.MonsterHarm(by.Member.Level) * LevelCurves.Odds(by, at);
            harm *= (HUNDRED + usual.MightEdge(by)) / HUNDRED;
            harm *= weapons.FactorOf(by, story.Worth.Master);
            harm *= 1f + BY_CHANCE * dice.Share();
            harm *= by.Record.Number(FACTOR, 1f);
            harm *= StoryDifficulty.HarmFactor(story, by.Side);
            harm *= blow.DamageFactor;
            harm *= FactorOfStriker(by);
            harm *= FactorOfOther(at);
            return (float)harm;
        }

        private static float FactorOfStriker(Fighter by)
        {
            float factor = OnFighter.Has(by, BlowWords.FURY) ? IN_FURY : 1f;
            EffectOn beefiness = OnFighter.Find(by, BlowWords.BEEFINESS);
            return beefiness == null ? factor : factor * (1f + beefiness.Amount / HUNDRED);
        }

        private static float FactorOfOther(Fighter at)
        {
            float factor = at.Record.Number(FACTOR_WHEN_HIT, 1f);
            if (OnFighter.Has(at, BlowWords.SCREEN))
            {
                factor *= BEHIND_SCREEN;
            }

            return OnFighter.Has(at, BlowWords.REELS) ? factor * WHO_REELS : factor;
        }
    }
}
