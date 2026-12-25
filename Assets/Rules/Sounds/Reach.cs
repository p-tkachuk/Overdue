using System;

namespace Overdue.Sounds
{
    /// <summary>What the distance leaves of a sound, which its attenuation says.</summary>
    internal readonly struct Reach
    {
        // Up to these attenuations the distances are worked out in different ways.
        private const float LEAST = 0.01f;
        private const float MODERATE = 1f;
        private const float MOST = 4f;

        private const float FARTHEST = 4096f;
        private const float LOST = 2971f;
        private const float NARROWING = 3.5f;
        private const float FAR_OF_ONE = 1125f;
        private const float NEAR_OF_ONE = 250f;

        // From this far distance on, walls count no more.
        private const float THROUGH_WALLS = 4000f;

        // All of the sound is left up to the near distance, and nothing from the far one on.
        private readonly float near;
        private readonly float far;

        /// <param name="attenuation">0 and less for a sound that is the same everywhere.</param>
        public Reach(float attenuation)
        {
            IsEverywhere = attenuation <= 0f;
            if (IsEverywhere || attenuation > MOST)
            {
                far = near = 0f;
            }
            else if (attenuation <= LEAST)
            {
                far = near = FARTHEST;
            }
            else if (attenuation <= MODERATE)
            {
                far = FARTHEST - LOST * attenuation;
                near = far / (1f + NARROWING * attenuation);
            }
            else
            {
                far = FAR_OF_ONE / attenuation;
                near = NEAR_OF_ONE / attenuation;
            }
        }

        public bool IsEverywhere { get; }

        /// <summary>Whether walls take something of it away.</summary>
        public bool IsWalled => !IsEverywhere && far < THROUGH_WALLS;

        /// <summary>The share that is left at a distance, from 0 to 1.</summary>
        public float At(float distance)
        {
            if (IsEverywhere)
            {
                return 1f;
            }

            // Written so that a distance that is no number leaves nothing.
            return distance < far ? Math.Min((far - distance) / (far - near), 1f) : 0f;
        }
    }
}
