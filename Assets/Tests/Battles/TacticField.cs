using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Battles;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>
    /// The field of a made-up battle. A path goes by as few ways as possible around whoever is there, and a line is
    /// clear unless a test has put something in its way.
    /// </summary>
    internal sealed class TacticField : IField
    {
        /// <summary>The lines that are not clear, from spot to spot, such as "1-3". The way back is another.</summary>
        public HashSet<string> Blocked { get; } = new HashSet<string>();

        /// <summary>The lines that were asked for with somebody to be passed over: "1-3 past Rat".</summary>
        public HashSet<string> Passed { get; } = new HashSet<string>();

        public bool IsClear(Battle battle, Spot from, Spot to, Fighter through = null)
        {
            string line = from.Block.Number + "-" + to.Block.Number;
            if (through != null)
            {
                Passed.Add(line + " past " + through.Member.Name);
            }

            return from != to && !Blocked.Contains(line);
        }

        public IReadOnlyList<Spot> PathTo(Battle battle, Spot from, Spot to)
        {
            var before = new Dictionary<Spot, Spot> { [from] = null };
            var next = new Queue<Spot>(new[] { from });
            while (next.Count > 0 && !before.ContainsKey(to))
            {
                Spot at = next.Dequeue();
                foreach (Spot beside in at.Ways.Select(way => battle.SpotOf(way.To)).Where(spot => spot != null))
                {
                    if (!before.ContainsKey(beside) && (beside == to || battle.At(beside) == null))
                    {
                        before[beside] = at;
                        next.Enqueue(beside);
                    }
                }
            }

            if (!before.ContainsKey(to))
            {
                return null;
            }

            var path = new List<Spot>();
            for (Spot at = to; at != from; at = before[at])
            {
                path.Insert(0, at);
            }

            return path;
        }

        public void Lay(Battle battle) => throw new NotSupportedException();

        public bool CanStrike(Spot from, Spot to) => throw new NotSupportedException();

        public bool CanShoot(Battle battle, Spot from, Spot to) => throw new NotSupportedException();

        public Reach ReachOf(IReadOnlyList<Effect> effects) => throw new NotSupportedException();

        public IReadOnlyList<Fighter> ReachedBy(Battle battle, Reach reach, Spot around, bool isTurned = false) =>
            throw new NotSupportedException();
    }
}
