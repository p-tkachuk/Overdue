using System;
using Overdue.Chance;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>Says whether blows land, and what they do.</summary>
    public sealed class Blows : IBlows
    {
        // The variable of the story that keeps the harm of the last blow that has landed.
        private const string LAST_HARM = "func_lastbattledamage";

        // One who reels already is hurt so much more by a blow that is not a plain one.
        private const float REELING_ALREADY = 2f;

        private readonly IFighterEffects effects;
        private readonly Dice dice;
        private readonly BlowChance chance;
        private readonly BlowHarm harm;

        public Blows(IGameRecords records, IMembers members, IThings things, IFighterEffects effects, Dice dice)
        {
            this.effects = effects;
            this.dice = dice;
            var usual = new UsualFigures(members);
            chance = new BlowChance(usual);
            harm = new BlowHarm(usual, new WeaponWorth(records, things), dice);
        }

        public float Chance(Story story, Fighter by, Fighter at, Blow blow) => chance.Of(by, at, blow);

        public BlowResult Strike(Story story, Fighter by, Fighter at, Blow blow)
        {
            if (Carries(blow, BlowWords.TAUNT))
            {
                return new BlowResult(true, 0);
            }

            bool wasReeling = OnFighter.Has(at, BlowWords.REELS);
            if (Carries(blow, BlowWords.REELS))
            {
                effects.Put(at, blow.Effects, lasts: false);
            }
            else
            {
                effects.TakeOff(at, BlowWords.REELS);
            }

            bool neverMisses = Carries(blow, BlowWords.NEVER_MISSES);
            if (OnFighter.Has(at, BlowWords.INVULNERABLE))
            {
                return new BlowResult(neverMisses, 0);
            }

            if (!neverMisses && dice.Share() >= chance.Of(by, at, blow))
            {
                return new BlowResult(false, 0);
            }

            // The dice are thrown for one without harm too.
            float damage = harm.Draw(story, by, at, blow);
            if (Carries(blow, BlowWords.NO_HARM))
            {
                damage = 0f;
            }
            else if (wasReeling && blow.Effects.Count > 0)
            {
                damage *= REELING_ALREADY;
            }

            story.Variables.Set(LAST_HARM, damage);
            return new BlowResult(true, (int)damage);
        }

        public float Damage(Story story, Fighter by, Fighter at, Blow blow) => harm.Draw(story, by, at, blow);

        public void Hurt(Fighter who, float damage)
        {
            Member member = who.Member;
            member.Health = Math.Min(Math.Max(member.Health - damage, 0f), member.MostHealth);
        }

        public float FactorOf(Story story, Fighter by) => StoryDifficulty.HarmFactor(story, by.Side);

        private static bool Carries(Blow blow, string effect)
        {
            for (int index = 0; index < blow.Effects.Count; index++)
            {
                if (blow.Effects[index].Name == effect)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
