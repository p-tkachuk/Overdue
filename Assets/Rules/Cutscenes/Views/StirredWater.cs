using System;

namespace Overdue.Cutscenes
{
    /// <summary>The map's water, which a quake stirs up and which calms down after it.</summary>
    internal sealed class StirredWater
    {
        private const float STIRRED_SWELL = 10f;

        /// <summary>How long the water takes to be still again, in seconds.</summary>
        private const float CALMING = 5f;

        /// <summary>The share of itself that the swell loses while it calms down, per second at each moment.</summary>
        private const double LOSS = 0.6;

        /// <summary>What such a loss alone would leave when the water has to be still.</summary>
        private static readonly double REST = Math.Exp(-LOSS * CALMING);

        private bool isCalming;

        /// <summary>For how many seconds it has been calming down.</summary>
        private double calmed;

        /// <summary>How much the waves are raised; 0 for not at all.</summary>
        public float Swell { get; private set; }

        public void Stir()
        {
            Swell = STIRRED_SWELL;
            isCalming = false;
        }

        /// <summary>Lets raised water begin to calm down. Water that does so already goes on as it was.</summary>
        public void Calm()
        {
            if (Swell > 0f && !isCalming)
            {
                isCalming = true;
                calmed = 0;
            }
        }

        public void Still()
        {
            Swell = 0f;
            isCalming = false;
        }

        public void Step(float seconds)
        {
            if (!isCalming)
            {
                return;
            }

            calmed += seconds;
            if (calmed >= CALMING)
            {
                Still();
                return;
            }

            Swell = STIRRED_SWELL * CalmingShare(calmed);
        }

        /// <summary>
        /// How much of the swell is left: less and less is lost, and the rest goes little by little, so that the end is
        /// no jump.
        /// </summary>
        private static float CalmingShare(double seconds)
        {
            double passed = seconds / CALMING;
            return (float)(Math.Exp(-LOSS * seconds) - REST * passed * passed * passed);
        }
    }
}
