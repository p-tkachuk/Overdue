using System;
using System.Numerics;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Showing;

namespace Overdue.Unity.Levels
{
    /// <summary>What a frame shows of the look of a thing that can change at any time.</summary>
    internal readonly struct ThingLook
    {
        // By how much one is seen that stands too near to the eye.
        private const float ALPHA_OF_NEAR = 0.1f;

        public ThingLook(Entity thing, Shown shown)
        {
            Look look = thing.Look;
            Blend = look.Blend;
            Alpha = Math.Clamp(look.Alpha, 0f, 1f);
            Glow = Math.Clamp(look.Glow, 0f, 1f);
            Drift = look.Drift;
            if (IsAmong(shown, thing))
            {
                Alpha = IsSeenThrough ? Math.Min(Alpha, ALPHA_OF_NEAR) : ALPHA_OF_NEAR;
                Blend = Blend.Mixes;
            }
        }

        /// <summary><see cref="Models.Blend.Covers"/> for one that is drawn as its model says.</summary>
        public Blend Blend { get; }

        /// <summary>From 0 to 1, as is <see cref="Glow"/>.</summary>
        public float Alpha { get; }

        public float Glow { get; }

        public Vector2 Drift { get; }

        public bool IsSeenThrough => Blend != Blend.Covers;

        /// <summary>Whether there is anything to see of it.</summary>
        public bool IsThere => !IsSeenThrough || Alpha > 0 || Glow > 0;

        // Mostly there is nobody, or one alone.
        private static bool IsAmong(Shown shown, Entity thing)
        {
            for (int index = 0; index < shown.Near.Count; index++)
            {
                if (shown.Near[index] == thing)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
