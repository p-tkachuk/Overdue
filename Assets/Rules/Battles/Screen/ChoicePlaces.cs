using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>The spots to which somebody can step.</summary>
    internal sealed class ChoicePlaces
    {
        /// <summary>How many of them can have an icon and a number.</summary>
        public const int MOST = 7;

        private static readonly IReadOnlyList<string> CLOSED = new[] { "nontarget", "nomove" };

        private readonly ChoiceState state;

        public ChoicePlaces(ChoiceState state) => this.state = state;

        /// <summary>
        /// How many icons are up: one for each spot that there was as the command was given. They mean the spots that
        /// there are now.
        /// </summary>
        public int Icons { get; private set; }

        public void Start() => Icons = Math.Min(MOST, For(state.Asked).Count);

        /// <summary>In the order of the ways.</summary>
        public IReadOnlyList<Spot> For(Fighter one) => one.Spot == null
            ? Array.Empty<Spot>()
            : one.Spot.Ways.Select(way => state.Battle.SpotOf(way.To)).Where(IsFree).ToArray();

        private bool IsFree(Spot spot) =>
            spot != null && state.Battle.At(spot) == null && !CLOSED.Any(spot.Block.Words.ContainsKey)
            && !state.Battle.Waiting.Any(turn => turn.Deed == Deed.Move && turn.To == spot);
    }
}
