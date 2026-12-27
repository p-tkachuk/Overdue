using System;

namespace Overdue.Battles
{
    /// <summary>
    /// The clock by which a gauge fills in jerks. How fast it fills goes smoothly up and down between nothing and twice
    /// as fast as without them. It is the same for everybody.
    /// </summary>
    internal sealed class GaugeJerks
    {
        // How fast it goes up and down: so much of a circle in a second.
        private const double SPEED = 20.0;
        private const double CIRCLE = 2.0 * Math.PI;

        private double angle;

        /// <summary>Time goes by.</summary>
        /// <returns>How many seconds without jerks would fill as much.</returns>
        public float GoOn(float seconds)
        {
            // All of the seconds are added up, and not only looked at once, so it is the same in short and long frames.
            double next = angle + SPEED * seconds;
            double filling = seconds + (Math.Cos(angle) - Math.Cos(next)) / SPEED;
            angle = next % CIRCLE;
            return (float)filling;
        }
    }
}
