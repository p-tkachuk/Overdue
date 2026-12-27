using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>
    /// Whether somebody is seen by his enemies, and where he can hide. The dead see as well as the living.
    /// </summary>
    internal sealed class CoverSearch
    {
        private readonly IField field;
        private readonly BattleSides sides;

        public CoverSearch(IField field, BattleSides sides)
        {
            this.field = field;
            this.sides = sides;
        }

        /// <summary>Whether at least one enemy has a clear line to him.</summary>
        public bool IsSeen(Battle battle, Fighter who) =>
            who.Spot != null && IsSeenBy(EnemiesOf(battle, who), battle, who);

        /// <summary>The nearest free spot that at least one enemy does not see.</summary>
        /// <returns>Null when he is not seen where he is, or can get to none.</returns>
        public Spot Find(Battle battle, Fighter who)
        {
            if (who.Spot == null)
            {
                return null;
            }

            IReadOnlyList<Fighter> enemies = EnemiesOf(battle, who);
            if (!IsSeenBy(enemies, battle, who))
            {
                return null;
            }

            Spot nearest = null;
            int fewest = int.MaxValue;
            foreach (Spot spot in battle.Spots.Where(spot => IsCover(spot, enemies, battle, who)))
            {
                int distance = field.PathTo(battle, who.Spot, spot)?.Count ?? int.MaxValue;
                if (distance < fewest)
                {
                    (nearest, fewest) = (spot, distance);
                }
            }

            return nearest;
        }

        private IReadOnlyList<Fighter> EnemiesOf(Battle battle, Fighter who) =>
            BattleSides.EnemiesOf(battle, who, sides.FightsParty(who)).ToList();

        private bool IsSeenBy(IReadOnlyList<Fighter> enemies, Battle battle, Fighter who) =>
            enemies.Any(enemy => field.IsClear(battle, who.Spot, enemy.Spot));

        // He is on his way there, so he does not stand in the line himself.
        private bool IsCover(Spot spot, IReadOnlyList<Fighter> enemies, Battle battle, Fighter who) =>
            battle.At(spot) == null && enemies.Any(enemy => !field.IsClear(battle, enemy.Spot, spot, who));
    }
}
