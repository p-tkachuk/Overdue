using System.Linq;
using System.Numerics;
using Overdue.Asking;

namespace Overdue.Battles
{
    /// <summary>The commands that change the net of ways: where a spot is, and where one can step from it.</summary>
    internal sealed class WayCommands
    {
        private const int X = 1, Y = 2, Z = 3;

        public void AddTo(AddBattleCommand add)
        {
            add("battle_attachnode", Attach);
            add("battle_detachnode", Detach);
            add("battle_positionnode", Move);
        }

        private static void Attach(ICall call, FoughtBattle battle)
        {
            Spot from = battle.SpotOf(call, 0);
            Spot to = battle.SpotOf(call, 1);
            if (from != null && to != null && from != to && !from.LeadsTo(to))
            {
                from.Ways.Add(new Way(to.Block.Number, null));
            }
        }

        private static void Detach(ICall call, FoughtBattle battle)
        {
            Spot from = battle.SpotOf(call, 0);
            Spot to = battle.SpotOf(call, 1);
            if (from == null || to == null)
            {
                return;
            }

            // The layout can have the same way more than once.
            foreach (Way way in from.Ways.Where(way => way.To == to.Block.Number).ToList())
            {
                from.Ways.Remove(way);
            }
        }

        private static void Move(ICall call, FoughtBattle battle)
        {
            Spot spot = battle.SpotOf(call, 0);
            if (spot != null)
            {
                var place = new Vector3((float)call.Number(X), (float)call.Number(Y), (float)call.Number(Z));
                spot.Entity.PutAt(place, spot.Entity.Angles);
            }
        }
    }
}
