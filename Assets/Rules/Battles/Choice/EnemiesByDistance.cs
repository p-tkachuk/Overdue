using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>
    /// The living enemies of somebody, the nearest first. How far one is, is the number of spots on the way to him.
    /// </summary>
    internal sealed class EnemiesByDistance
    {
        private const int BESIDE = 1;

        // Farther away than anybody to whom there is a way.
        private const int OUT_OF_REACH = int.MaxValue;

        private readonly List<(Fighter Who, int Distance)> all;

        /// <param name="who">He has a spot.</param>
        /// <param name="fightsParty">Which side his enemies are.</param>
        public EnemiesByDistance(IField field, Battle battle, Fighter who, bool fightsParty)
        {
            all = BattleSides.EnemiesOf(battle, who, fightsParty).Where(one => !one.IsDead)
                .Select(one => (one, field.PathTo(battle, who.Spot, one.Spot)?.Count ?? OUT_OF_REACH)).ToList();
            Sort();
        }

        public int Count => all.Count;

        public Fighter this[int place] => all[place].Who;

        /// <summary>All of them, in this order.</summary>
        public IEnumerable<Fighter> All => all.Select(one => one.Who);

        /// <summary>Those who are as near as the first.</summary>
        public IEnumerable<Fighter> Nearest => AllAt(all[0].Distance);

        /// <summary>Those who are only one step away.</summary>
        public IEnumerable<Fighter> Beside => AllAt(BESIDE);

        private IEnumerable<Fighter> AllAt(int distance) =>
            all.Where(one => one.Distance == distance).Select(one => one.Who);

        // Those who are equally far away change their order in it. That decides whom somebody hits, so it has to be
        // done in just this way, and no other sort will do.
        private void Sort()
        {
            for (int last = all.Count - 1; last > 0; last--)
            {
                int farthest = 0;
                for (int place = 1; place <= last; place++)
                {
                    if (all[place].Distance > all[farthest].Distance)
                    {
                        farthest = place;
                    }
                }

                (all[farthest], all[last]) = (all[last], all[farthest]);
            }
        }
    }
}
