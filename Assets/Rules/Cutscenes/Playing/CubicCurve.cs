using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>
    /// A cubic curve from one value to another that leaves and arrives with given rates. The rates are changes over the
    /// whole curve.
    /// </summary>
    internal readonly struct CubicCurve
    {
        private const float DEGREE = 3f;

        // The curve is from + leaving·s + squared·s² + cubed·s³ at the share s.
        private readonly Vector3 from;
        private readonly Vector3 leaving;
        private readonly Vector3 squared;
        private readonly Vector3 cubed;

        public CubicCurve(Vector3 from, Vector3 leaving, Vector3 to, Vector3 arriving)
        {
            // Of the change alone, so that a value that rests stays exactly the same.
            Vector3 change = to - from;
            this.from = from;
            this.leaving = leaving;
            squared = DEGREE * change - 2f * leaving - arriving;
            cubed = leaving + arriving - 2f * change;
        }

        /// <param name="share">How much of the curve has passed, 0 to 1.</param>
        public Vector3 ValueAt(float share) => from + share * (leaving + share * (squared + share * cubed));

        /// <summary>How fast the value changes there, as a change over the whole curve.</summary>
        public Vector3 RateAt(float share) => leaving + share * (2f * squared + share * DEGREE * cubed);
    }
}
