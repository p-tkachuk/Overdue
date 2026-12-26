using System;
using System.Collections.Generic;
using Overdue.Chance;

namespace Overdue.Scenes
{
    /// <summary>
    /// Chance for what is drawn anew in each frame. While the time stands still it gives the numbers of the frame
    /// before again, so that nothing flickers then.
    /// </summary>
    internal sealed class SteadyDice
    {
        private readonly Dice dice;
        private readonly List<float> given = new List<float>();
        private int next;

        public SteadyDice(Dice dice)
        {
            this.dice = dice;
            Share = Next;
        }

        /// <summary>Gives a number from 0 to 1 at each call.</summary>
        public Func<float> Share { get; }

        /// <summary>Another frame.</summary>
        public void Begin(bool isStill)
        {
            next = 0;
            if (!isStill)
            {
                given.Clear();
            }
        }

        private float Next()
        {
            if (next == given.Count)
            {
                given.Add(dice.Share());
            }

            return given[next++];
        }
    }
}
