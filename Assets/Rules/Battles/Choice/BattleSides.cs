using System.Collections.Generic;
using System.Linq;
using Overdue.Chance;

namespace Overdue.Battles
{
    /// <summary>
    /// For which of the two sides somebody counts, and whom he fights. A side is told by whether it is that of the
    /// party. Who has lost his mind has a coin thrown each time he is asked for, so nobody asks more often than he has
    /// to.
    /// </summary>
    internal sealed class BattleSides
    {
        // The effects by which somebody does not count for the side to which he belongs.
        private const string MINDLESS = "nuts";
        private const string ENSLAVED = "psyslave";

        private const int COIN = 2;

        private readonly Dice dice;

        public BattleSides(Dice dice)
        {
            this.dice = dice;
        }

        /// <summary>Those who are on a spot. Everybody else only comes or goes, and does not matter.</summary>
        public static IEnumerable<Fighter> Present(Battle battle) => battle.Fighters.Where(one => one.Spot != null);

        /// <summary>Whether somebody counts for the side of the party now.</summary>
        public bool CountsForParty(Fighter one) =>
            Has(one, MINDLESS) ? IsPartyThrown() : one.IsFriend != Has(one, ENSLAVED);

        /// <summary>Whether the side of somebody's enemies is that of the party now.</summary>
        public bool FightsParty(Fighter one) => Has(one, MINDLESS) ? IsPartyThrown() : !CountsForParty(one);

        /// <summary>
        /// Somebody's enemies, in the order of the battle, the dead too. Only to which side they belong matters here,
        /// and not what is on them.
        /// </summary>
        /// <param name="fightsParty">What <see cref="FightsParty"/> has said for him.</param>
        public static IEnumerable<Fighter> EnemiesOf(Battle battle, Fighter who, bool fightsParty) =>
            Present(battle).Where(one => one != who && one.IsFriend == fightsParty);

        private static bool Has(Fighter one, string effect) => one.Effects.Any(on => on.Name == effect);

        private bool IsPartyThrown() => dice.Below(COIN) == 0;
    }
}
