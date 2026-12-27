using System;
using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>
    /// The bouge that the bars of the party show. They are empty at first, and run after what everybody has.
    /// </summary>
    internal sealed class ChoiceBouge
    {
        // How much of the most that he can have it runs in a second.
        private const float SPEED = 0.3f;

        private readonly ChoiceState state;
        private float[] shown = Array.Empty<float>();

        public ChoiceBouge(ChoiceState state) => this.state = state;

        /// <summary>For each of the party.</summary>
        public IReadOnlyList<float> Shown => shown;

        public void Begin() => shown = new float[state.Party.Count];

        public void Run(float seconds)
        {
            for (int place = 0; place < shown.Length; place++)
            {
                float to = state.Party[place].Member.Bouge;
                float step = SPEED * state.Party[place].Member.MostBouge * seconds;
                shown[place] = shown[place] < to
                    ? Math.Min(to, shown[place] + step)
                    : Math.Max(to, shown[place] - step);
            }
        }

        /// <summary>What the bar of one of the party shows, without what is behind the point.</summary>
        public int WholeOf(Fighter one)
        {
            for (int place = 0; place < shown.Length; place++)
            {
                if (state.Party[place] == one)
                {
                    return (int)shown[place];
                }
            }

            return 0;
        }
    }
}
