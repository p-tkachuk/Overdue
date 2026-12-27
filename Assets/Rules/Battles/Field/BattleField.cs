using System.Collections.Generic;
using System.Numerics;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>The ground of whatever battle it is asked about. It keeps nothing of it.</summary>
    public sealed class BattleField : IField
    {
        // In units, from spot to spot.
        private const float FARTHEST_SHOT = 1850f;

        public void Lay(Battle battle)
        {
            foreach (Block block in battle.Layout.Blocks)
            {
                if (block.Kind == BlockKind.Spot)
                {
                    battle.Spots.Add(SpotMaker.Make(battle.Level, block));
                }
            }
        }

        public bool CanStrike(Spot from, Spot to) => from != to && from.LeadsTo(to) && SpotWords.AreInOneArea(from, to);

        public IReadOnlyList<Spot> PathTo(Battle battle, Spot from, Spot to) => PathFinder.Find(battle, from, to);

        public bool IsClear(Battle battle, Spot from, Spot to, Fighter through = null) =>
            from != to && LineOfSight.IsClear(battle, from, to, through);

        public bool CanShoot(Battle battle, Spot from, Spot to) =>
            Vector3.Distance(from.Place, to.Place) <= FARTHEST_SHOT && IsClear(battle, from, to);

        public Reach ReachOf(IReadOnlyList<Effect> effects) => ReachReader.Read(effects);

        public IReadOnlyList<Fighter> ReachedBy(Battle battle, Reach reach, Spot around, bool isTurned = false)
        {
            var reached = new List<Fighter>();
            foreach (Fighter fighter in battle.Fighters)
            {
                if (ReachedOnes.Has(fighter, reach, around, isTurned))
                {
                    reached.Add(fighter);
                }
            }

            return reached;
        }
    }
}
