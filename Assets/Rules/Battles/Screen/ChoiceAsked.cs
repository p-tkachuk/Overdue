using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>
    /// Who of the party is asked what he is to do, and where his plaque is. It can be another one in every frame, also
    /// in the middle of a choice: then he goes on with it.
    /// </summary>
    internal sealed class ChoiceAsked
    {
        // Of a gauge.
        private const float FULL = 1f;

        // A plaque with the row above it, where the commands are.
        private const int WIDTH = 200;
        private const int TOP = 363;
        private const int BOTTOM = 497;

        // The left sides of the plaques, by how many there are.
        private static readonly IReadOnlyList<IReadOnlyList<int>> LEFTS = new[]
        {
            new int[0], new[] { 220 }, new[] { 115, 325 }, new[] { 10, 220, 430 },
        };

        private readonly ChoiceState state;
        private readonly ChoiceUp up;

        public ChoiceAsked(ChoiceState state, ChoiceUp up)
        {
            this.state = state;
            this.up = up;
        }

        /// <summary>The left side of the plaque of who is asked, or was last.</summary>
        public int Left { get; private set; }

        private int Place => state.Party.TakeWhile(one => one != state.Asked).Count();

        /// <summary>The left side of a plaque, from 0.</summary>
        public int LeftAt(int place) => LEFTS[state.Party.Count][place];

        /// <summary>
        /// He is asked as long as he can choose, or until the player points at another one's plaque while it is about
        /// commands. Then it is the first who is ready. One without a spot is not asked, and nobody in his place.
        /// </summary>
        /// <param name="pointer">Null while it is not for the battle.</param>
        public void Follow(Vector2? pointer)
        {
            if (state.Asked != null && !state.Course.CanChoose(state.Asked))
            {
                state.Asked = null;
            }

            if (pointer is Vector2 at && state.Stage == ChoosingOf.Command && !up.IsLooking)
            {
                state.Asked = PointedAt(at) ?? state.Asked;
            }

            state.Asked ??= FirstReady();
            if (state.Asked?.Spot == null)
            {
                state.Asked = null;
            }
            else
            {
                Left = LeftAt(Place);
            }
        }

        /// <summary>The next one who can choose is asked, round the party; he stays when there is no other.</summary>
        public void Next()
        {
            int before = Place;
            state.Asked = state.Party.Skip(before + 1).Concat(state.Party.Take(before))
                .FirstOrDefault(state.Course.CanChoose) ?? state.Asked;
        }

        private static bool IsAt(int left, Vector2 pointer) =>
            pointer.X >= left && pointer.X <= left + WIDTH && pointer.Y >= TOP && pointer.Y <= BOTTOM;

        private Fighter PointedAt(Vector2 pointer) => state.Party
            .Where((one, place) => IsAt(LeftAt(place), pointer))
            .FirstOrDefault(state.Course.CanChoose);

        // One who has died with a full gauge is still ready. But that goes by who had the place as the battle began,
        // whoever has it now.
        private Fighter FirstReady() => state.Party
            .Where((one, place) => state.Course.CanChoose(one)
                || (place < state.PartyAtStart.Count && state.PartyAtStart[place].Gauge >= FULL))
            .FirstOrDefault();
    }
}
