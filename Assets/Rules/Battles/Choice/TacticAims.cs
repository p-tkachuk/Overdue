using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Basics;
using Overdue.Chance;

namespace Overdue.Battles
{
    /// <summary>Finds the spot at which a move is aimed.</summary>
    internal sealed class TacticAims
    {
        // The key that stands for the number of a block.
        private const string NUMBER_KEY = "uid";

        private const char VARIABLE_MARK = '@';

        // How many places it goes on among those beside him for each number of the dice.
        private const int PLACES_A_NUMBER = 2;

        private readonly IField field;
        private readonly BattleSides sides;
        private readonly Func<string, double> numbers;
        private readonly Dice dice;

        public TacticAims(IField field, BattleSides sides, Func<string, double> numbers, Dice dice)
        {
            this.field = field;
            this.sides = sides;
            this.numbers = numbers;
            this.dice = dice;
        }

        /// <summary>Null for nobody, and for everybody whom somebody without a spot aims at.</summary>
        public Spot Find(Battle battle, Fighter who, Aim aim)
        {
            if (who.Spot == null)
            {
                return null;
            }

            return aim.Kind switch
            {
                AimKind.Nobody => null,
                AimKind.Himself => who.Spot,
                AimKind.Block => FindBlock(battle, aim),
                _ => FindEnemy(battle, who, aim)?.Spot,
            };
        }

        private Fighter FindEnemy(Battle battle, Fighter who, Aim aim)
        {
            bool fightsParty = sides.FightsParty(who);
            var enemies = new EnemiesByDistance(field, battle, who, fightsParty);
            if (enemies.Count == 0)
            {
                return null;
            }

            switch (aim.Kind)
            {
                case AimKind.NearestEnemy:
                    return aim.Choice == AimChoice.Any
                        ? enemies[0]
                        : ByHealth(enemies.Nearest, aim.Choice, MathF.Truncate);
                case AimKind.EnemyBeside:
                    return FindBeside(enemies);
                case AimKind.AnyEnemy:
                    return aim.Choice == AimChoice.Any
                        ? FindAny(enemies)
                        : ByHealth(fightsParty ? PartyOf(battle) : enemies.All, aim.Choice, health => health);
                default:
                    throw new ArgumentOutOfRangeException(nameof(aim));
            }
        }

        // The last one is never taken but when he is alone.
        private Fighter FindAny(EnemiesByDistance enemies) =>
            enemies.Count == 1 ? enemies[0] : enemies[dice.Below(enemies.Count - 1)];

        // Goes round and round among those beside him, by a number that counts all enemies.
        private Fighter FindBeside(EnemiesByDistance enemies)
        {
            List<Fighter> beside = enemies.Beside.ToList();
            return beside.Count == 0
                ? null
                : beside[dice.Below(enemies.Count) * PLACES_A_NUMBER % beside.Count];
        }

        // With the dead, and without the friends who help it.
        private static IEnumerable<Fighter> PartyOf(Battle battle) =>
            BattleSides.Present(battle).Where(one => one.Side == Side.Party);

        // Null when there is nobody. Each one has to beat what barOf makes of the health of who is chosen so far; of
        // several who are the same the first is taken.
        private static Fighter ByHealth(IEnumerable<Fighter> all, AimChoice choice, Func<float, float> barOf)
        {
            Fighter chosen = null;
            foreach (Fighter one in all)
            {
                if (chosen == null || IsBetter(one.Member.Health, barOf(chosen.Member.Health), choice))
                {
                    chosen = one;
                }
            }

            return chosen;
        }

        private static bool IsBetter(float health, float bar, AimChoice choice) =>
            choice == AimChoice.LeastHealth ? health < bar : health > bar;

        private Spot FindBlock(Battle battle, Aim aim)
        {
            IEnumerable<Fighter> present = BattleSides.Present(battle);
            if (!string.Equals(aim.Key, NUMBER_KEY, StringComparison.OrdinalIgnoreCase))
            {
                return present.FirstOrDefault(one => HasWord(one.Block, aim.Key, aim.Value))?.Spot;
            }

            int number = (int)(aim.Value.StartsWith(VARIABLE_MARK) ? numbers(aim.Value) : LeadingNumber.Of(aim.Value));
            return battle.SpotOf(number) ?? present.FirstOrDefault(one => one.Number == number)?.Spot;
        }

        private static bool HasWord(Block block, string key, string value) =>
            block != null && block.Words.TryGetValue(key, out string found) && found == value;
    }
}
