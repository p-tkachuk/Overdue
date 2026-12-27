using System;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>Whether what a rule asks for is so.</summary>
    internal sealed class TacticConditions
    {
        private const float HUNDREDTHS = 100f;

        private readonly BattleSides sides;
        private readonly CoverSearch cover;
        private readonly Func<string, double> numbers;

        public TacticConditions(BattleSides sides, CoverSearch cover, Func<string, double> numbers)
        {
            this.sides = sides;
            this.cover = cover;
            this.numbers = numbers;
        }

        /// <summary>Looks at the conditions of a rule no further than needed, as looking can throw dice.</summary>
        public bool Hold(Battle battle, Fighter who, Rule rule) => rule.IsAnyEnough
            ? rule.Conditions.Any(condition => Holds(battle, who, condition))
            : rule.Conditions.All(condition => Holds(battle, who, condition));

        private bool Holds(Battle battle, Fighter who, Condition condition) => condition.Topic switch
        {
            Topic.Always => true,
            Topic.IsSeen => cover.IsSeen(battle, who),
            _ => Compare(ValueOf(battle, who, condition), condition.Comparison, condition.Number),
        };

        private static bool Compare(double value, Comparison comparison, int number) => comparison switch
        {
            Comparison.Less => value < number,
            Comparison.Equal => value == number,
            Comparison.More => value > number,
            Comparison.Unequal => value != number,
            _ => throw new ArgumentOutOfRangeException(nameof(comparison)),
        };

        // A whole number.
        private double ValueOf(Battle battle, Fighter who, Condition condition) => condition.Topic switch
        {
            Topic.Health => Math.Truncate(who.Member.Health),
            Topic.HealthShare => Math.Truncate(HealthShareOf(who)),
            Topic.EnemiesBeside => CountEnemiesBeside(battle, who),
            Topic.Enemies => CountEnemies(battle, who),
            Topic.Friends => CountFriends(battle, who),
            Topic.Variable => Math.Truncate(numbers(condition.Variable)),
            _ => throw new ArgumentOutOfRangeException(nameof(condition)),
        };

        // Each step is rounded to a float, also where the runtime reckons more exactly: 57 of 100 are 57 then, not 56.
        private static float HealthShareOf(Fighter who)
        {
            float share = (float)(who.Member.Health / who.Member.MostHealth);
            return (float)(share * HUNDREDTHS);
        }

        private int CountEnemiesBeside(Battle battle, Fighter who)
        {
            if (who.Spot == null)
            {
                return 0;
            }

            bool fightsParty = sides.FightsParty(who);
            return who.Spot.Ways.Select(way => way.To).Distinct()
                .Select(battle.SpotOf).Where(spot => spot != null)
                .Select(battle.At).Where(one => one != null && !one.IsDead)
                .Count(one => sides.CountsForParty(one) == fightsParty);
        }

        // He is looked at himself too. For each one his side comes first, and then that of the enemies is asked anew.
        private int CountEnemies(Battle battle, Fighter who) => BattleSides.Present(battle)
            .Where(one => !one.IsDead).Count(one => sides.CountsForParty(one) == sides.FightsParty(who));

        private int CountFriends(Battle battle, Fighter who) => BattleSides.Present(battle)
            .Where(one => !one.IsDead && one != who)
            .Count(one => sides.CountsForParty(one) == sides.CountsForParty(who));
    }
}
