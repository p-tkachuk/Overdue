using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>
    /// The view's way back from a scene's camera to the player's. It leaves as fast as the scene's view was moving, and
    /// arrives at rest.
    /// </summary>
    internal sealed class Glide : IGlide
    {
        /// <summary>How long it takes, in seconds.</summary>
        private const float DURATION = 1.2f;

        private readonly CubicCurve place;
        private readonly CubicCurve look;
        private readonly View to;

        /// <summary>In seconds, and finer than a frame's, so that adding up many frames loses nothing.</summary>
        private double passed;

        public Glide(View from, View to, Vector3 placeRate, Vector3 lookRate)
        {
            place = new CubicCurve(from.Place, placeRate * DURATION, to.Place, Vector3.Zero);
            look = new CubicCurve(from.Look, lookRate * DURATION, to.Look, Vector3.Zero);
            this.to = to;
            Now = from;
        }

        public View Now { get; private set; }

        public bool Step(float seconds)
        {
            passed += seconds;
            if (passed >= DURATION)
            {
                Now = to;
                return true;
            }

            float share = (float)(passed / DURATION);
            Now = new View(place.ValueAt(share), look.ValueAt(share));
            return false;
        }
    }
}
