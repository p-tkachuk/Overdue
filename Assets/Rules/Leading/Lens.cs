using System;

namespace Overdue.Leading
{
    /// <summary>The angle of view, which goes on by the game's time.</summary>
    internal sealed class Lens : ILens
    {
        private const float USUAL = 90f;
        private const float WIDEST = 180f;

        // The way it is on, and how long that takes and has taken in seconds; it is on none when it takes no time.
        private float from;
        private float to;
        private float length;
        private float passed;
        private bool isSmooth;

        public float Angle { get; private set; } = USUAL;

        /// <summary>A level is entered: it is as usual, and on no way.</summary>
        public void Reset()
        {
            Angle = USUAL;
            length = 0f;
        }

        public void Set(float angle, float seconds = 0f, bool isSmooth = false)
        {
            if (!(angle > 0f && angle <= WIDEST))
            {
                return;
            }

            from = Angle;
            to = angle;
            length = seconds;
            passed = 0f;
            this.isSmooth = isSmooth;
            if (!(seconds > 0f))
            {
                length = 0f;
                Angle = angle;
            }
        }

        /// <summary>Goes on by a frame.</summary>
        public void Advance(float seconds)
        {
            if (length == 0f)
            {
                return;
            }

            passed += seconds;
            float share = passed / length;
            if (share >= 1f)
            {
                length = 0f;
                Angle = to;
                return;
            }

            // A smooth way goes like a sine from its lowest point to its highest.
            share = isSmooth ? (1f - MathF.Cos(share * MathF.PI)) / 2f : share;
            Angle = from + (to - from) * share;
        }
    }
}
