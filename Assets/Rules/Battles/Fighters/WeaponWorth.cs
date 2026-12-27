using System;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// Says how good a weapon is. Each is made for a part of the story: it is as good as none there, better before it
    /// and worse after it.
    /// </summary>
    internal sealed class WeaponWorth
    {
        private const string RATING = "weapon_rating";
        private const int LOWEST_RATING = 1;
        private const int HIGHEST_RATING = 7;

        // The record that names two others for each rating: where the part of the story begins and ends that it is for.
        private const string BALANCE = "Weapon Damage Balance";
        private const string BEGINS = "begin_";
        private const string ENDS = "end_";
        private const string LEVEL = "masterlevel";

        private const float FOR_RATING = 0.6f;
        private const float LEAST = 0.2f;
        private const float MOST = 4f;

        // An effect makes more of what a weapon has above this, and in any case the whole of it a tenth better.
        private const float NOT_MULTIPLIED = 0.7f;
        private const float A_TENTH_BETTER = 1.1f;

        private readonly IGameRecords records;
        private readonly IThings things;

        public WeaponWorth(IGameRecords records, IThings things)
        {
            this.records = records;
            this.things = things;
        }

        /// <summary>By what the weapon of somebody multiplies the harm of his blows, or his having none.</summary>
        /// <param name="storyLevel">The one by which monsters go.</param>
        public float FactorOf(Fighter fighter, float storyLevel)
        {
            float factor = PlainFactorOf(fighter.Member, storyLevel);
            EffectOn better = OnFighter.Find(fighter, BlowWords.BETTER_WEAPON);
            if (better == null)
            {
                return factor;
            }

            float raised = factor > NOT_MULTIPLIED
                ? NOT_MULTIPLIED + (factor - NOT_MULTIPLIED) * better.Amount : factor;
            return Math.Min(Math.Max(raised, factor * A_TENTH_BETTER), MOST);
        }

        private float PlainFactorOf(Member member, float storyLevel)
        {
            float rating = RatingOf(member);
            if (!(rating >= LOWEST_RATING && rating <= HIGHEST_RATING))
            {
                return 1f;
            }

            int right = RightRating(storyLevel);
            return right == 0 ? 1f : Math.Min(Math.Max(1f + FOR_RATING * (rating - right), LEAST), MOST);
        }

        // 0 for one without a weapon, or with one that has no rating.
        private float RatingOf(Member member)
        {
            foreach (Thing worn in member.Worn)
            {
                GameRecord record = records.Find(worn.Name);
                if (record != null && things.SlotOf(record) == Slot.Weapon)
                {
                    return record.Number(RATING);
                }
            }

            return 0f;
        }

        // The rating that is right for a level of the story; 0 for none. Where two meet, the higher one is.
        private int RightRating(float storyLevel)
        {
            GameRecord balance = records.Find(BALANCE);
            for (int rating = balance == null ? 0 : HIGHEST_RATING; rating >= LOWEST_RATING; rating--)
            {
                GameRecord begin = records.Find(balance.Text(BEGINS + rating));
                GameRecord end = records.Find(balance.Text(ENDS + rating));
                if (begin != null && end != null
                    && storyLevel >= begin.Number(LEVEL) && storyLevel <= end.Number(LEVEL))
                {
                    return rating;
                }
            }

            return 0;
        }
    }
}
