using System;

namespace Overdue.Sounds
{
    /// <summary>What the distance leaves of a sound, which its attenuation says or two distances.</summary>
    internal readonly struct Reach
    {
        // Up to these attenuations the distances are worked out in different ways.
        private const float LEAST = 0.01f;
        private const float MODERATE = 1f;
        private const float MOST = 4f;

        // In so many steps to 1 the game hands on the attenuation of what somebody is heard with.
        private const float STEPS = 63f;

        private const float FARTHEST = 4096f;
        private const float LOST = 2971f;
        private const float NARROWING = 3.5f;
        private const float FAR_OF_ONE = 1125f;
        private const float NEAR_OF_ONE = 250f;

        // From this far distance on, neither walls count nor from which side it comes, nor whether it is in sight.
        private const float THROUGH_WALLS = 4000f;

        // What the near distance can be of the far one.
        private const float LEAST_SHARE = 0.01f;
        private const float MOST_SHARE = 0.99f;

        // All of the sound is left up to the near distance, and nothing from the far one on.
        private readonly float near;
        private readonly float far;

        private readonly bool isFlat;

        /// <param name="attenuation">0 and less for a sound that is the same everywhere.</param>
        public Reach(float attenuation)
        {
            isFlat = false;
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

        private Reach(float near, float far, bool isFlat)
        {
            this.near = near;
            this.far = far;
            this.isFlat = isFlat;
            IsEverywhere = false;
        }

        public bool IsEverywhere { get; }

        /// <summary>Whether it is heard from its side, and softer behind walls.</summary>
        public bool IsPlaced => !IsEverywhere && !isFlat && far < THROUGH_WALLS;

        /// <summary>
        /// Whether it is heard of somebody who is out of sight too: one that is the same everywhere, or that goes very
        /// far.
        /// </summary>
        public bool IsHeardUnseen => IsEverywhere || far >= THROUGH_WALLS;

        /// <summary>
        /// Whether nothing of it comes as far as this, so that it is not played at all. Never so for one that is heard
        /// of somebody out of sight too.
        /// </summary>
        public bool IsLostAt(float distance) => !IsHeardUnseen && !(distance < far);

        /// <summary>
        /// An attenuation as the game hands on that of what somebody is heard with by itself or in a scene: the step
        /// at or below it, so that one below the first step is none, and the sound the same everywhere.
        /// </summary>
        public static float InSteps(float attenuation) =>
            attenuation >= 0f && attenuation <= MOST ? MathF.Truncate(attenuation * STEPS) / STEPS : attenuation;

        /// <summary>One of which all is left up to a distance, and nothing from another one on.</summary>
        /// <param name="isFlat">Whether only the distance counts, and neither its side nor a wall.</param>
        public static Reach Between(float near, float far, bool isFlat)
        {
            float whole = MathF.Truncate(far);
            float share = near < far ? Math.Clamp(near / far, LEAST_SHARE, MOST_SHARE) : MOST_SHARE;
            return new Reach(whole * share, whole, isFlat);
        }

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
