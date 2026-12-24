using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>
    /// A node of a path that follows a curve: a value, and how fast it changes there, per second. A roll or an angle of
    /// view is one number and lies in X.
    /// </summary>
    internal readonly struct CurveNode
    {
        /// <summary>The side of a place in the map.</summary>
        public const int MAP = 0;

        private readonly int side;
        private readonly Vector3 written;
        private readonly Vector3 writtenRate;

        public CurveNode(Vector3 value, Vector3 rate)
            : this(value, rate, MAP, value, rate)
        {
        }

        private CurveNode(Vector3 value, Vector3 rate, int side, Vector3 written, Vector3 writtenRate)
        {
            Value = value;
            Rate = rate;
            this.side = side;
            this.written = written;
            this.writtenRate = writtenRate;
        }

        public Vector3 Value { get; }

        public Vector3 Rate { get; }

        /// <summary>A place relative to a side. It is at (0, 0, 0) and at rest until it is worked out.</summary>
        public static CurveNode Beside(int side, Vector3 place, Vector3 rate) =>
            new CurveNode(Vector3.Zero, Vector3.Zero, side, place, rate);

        /// <summary>The node with its place worked out for a battle's sides; itself for a place in the map.</summary>
        public CurveNode WorkedOut(BattleSides sides)
        {
            if (side == MAP)
            {
                return this;
            }

            Cylinder cylinder = sides.Of(side);
            return new CurveNode(
                cylinder.PlaceOf(written), cylinder.DirectionOf(writtenRate), side, written, writtenRate);
        }
    }
}
