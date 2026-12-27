using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>Says of each fighter whether something reaches him.</summary>
    internal static class ReachedOnes
    {
        /// <param name="around">The spot in the middle; null for a reach that has none.</param>
        /// <param name="isTurned">Whether friends are meant by what is written for enemies.</param>
        public static bool Has(Fighter fighter, in Reach reach, Spot around, bool isTurned)
        {
            if (fighter.IsDead || fighter.Body == null)
            {
                return false;
            }

            switch (reach.Kind)
            {
                case ReachKind.Party:
                    return fighter.IsFriend && !IsSheltered(fighter);
                case ReachKind.AroundTarget:
                    return IsNear(fighter, reach, around) && !IsSpared(fighter, reach, isTurned)
                        && !IsSheltered(fighter);
                case ReachKind.AroundSelf:
                    return IsNear(fighter, reach, around) && !IsSpared(fighter, reach, isTurned);
                default:
                    return false;
            }
        }

        // Nobody is near when the one in the middle has given up his spot.
        private static bool IsNear(Fighter fighter, in Reach reach, Spot around) =>
            around != null && Vector3.Distance(fighter.Body.Place, around.Place) <= reach.Distance;

        private static bool IsSpared(Fighter fighter, in Reach reach, bool isTurned)
        {
            bool isMeantAsFriend = fighter.IsFriend != isTurned;
            return isMeantAsFriend ? reach.SparesParty : reach.SparesEnemies;
        }

        private static bool IsSheltered(Fighter fighter) => fighter.Spot != null && SpotWords.IsShelter(fighter.Spot);
    }
}
