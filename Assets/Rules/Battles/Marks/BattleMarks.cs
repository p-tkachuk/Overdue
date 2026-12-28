using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Battles
{
    /// <summary>
    /// What marks fighters and spots in the level: at whom the player aims, the net of ways, and the numbers that rise
    /// from somebody.
    /// </summary>
    public sealed class BattleMarks : IBattleMarks
    {
        private readonly Clock clock;
        private readonly MarkPieces pieces = new MarkPieces();
        private readonly MarkAims aims;
        private readonly NetOfWays net;
        private readonly NumbersRising numbers;

        /// <param name="choice">At whom it is aimed.</param>
        /// <param name="painter">For the numbers.</param>
        public BattleMarks(IPlayersChoice choice, IPainter painter, Clock clock)
        {
            this.clock = clock;
            var walls = new MarkWalls(pieces);
            var shape = new MarkShape(pieces);
            aims = new MarkAims(choice, clock, walls, new MarkSteps(clock, pieces, walls, shape));
            net = new NetOfWays(clock, pieces, shape);
            numbers = new NumbersRising(painter);
        }

        public bool IsNetShown { get; set; }

        public void Show(Battle battle, Shown shown)
        {
            if (battle.Phase == Phase.Arriving || battle.Phase == Phase.Fighting)
            {
                pieces.Begin(shown);
                aims.Add(battle);
                net.Follow(battle);
                if (battle.IsStepping || IsNetShown)
                {
                    net.Add(battle);
                }
            }

            numbers.Follow(battle, shown.Eye, clock.RealSeconds);
        }

        public void Paint(List<Cutout> to) => numbers.Paint(to);
    }
}
