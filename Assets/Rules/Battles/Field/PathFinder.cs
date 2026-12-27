using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>Finds the way from spot to spot around those that somebody has or is about to have.</summary>
    internal static class PathFinder
    {
        /// <summary>What <see cref="IField.PathTo"/> says.</summary>
        public static IReadOnlyList<Spot> Find(Battle battle, Spot from, Spot to)
        {
            // The spot before each one that was reached. The nearest go first, so it is reached by the fewest ways.
            var cameFrom = new Dictionary<Spot, Spot> { [from] = null };
            HashSet<Spot> closed = FindClosed(battle);
            var toGoOn = new Queue<Spot>();
            toGoOn.Enqueue(from);
            while (toGoOn.Count > 0 && !cameFrom.ContainsKey(to))
            {
                Spot spot = toGoOn.Dequeue();
                foreach (Way way in spot.Ways)
                {
                    Spot next = battle.SpotOf(way.To);
                    if (next != null && cameFrom.TryAdd(next, spot) && !closed.Contains(next))
                    {
                        toGoOn.Enqueue(next);
                    }
                }
            }

            return cameFrom.ContainsKey(to) ? Collect(cameFrom, from, to) : null;
        }

        // The spots that a path cannot lead over, though it can end there.
        private static HashSet<Spot> FindClosed(Battle battle)
        {
            var closed = new HashSet<Spot>();
            foreach (Fighter fighter in battle.Fighters)
            {
                if (fighter.Spot != null)
                {
                    closed.Add(fighter.Spot);
                }
            }

            foreach (Turn turn in battle.Waiting)
            {
                if (turn.Deed == Deed.Move)
                {
                    closed.Add(turn.To);
                }
            }

            return closed;
        }

        private static IReadOnlyList<Spot> Collect(Dictionary<Spot, Spot> cameFrom, Spot from, Spot to)
        {
            var path = new List<Spot>();
            for (Spot spot = to; spot != from; spot = cameFrom[spot])
            {
                path.Add(spot);
            }

            path.Reverse();
            return path;
        }
    }
}
