using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>A path of places, sizes, rolls or angles of view while it is played.</summary>
    internal sealed class CurveRun
    {
        private readonly Timeline<CurveNode> path;

        /// <summary>The index of the node to come.</summary>
        private int next;

        /// <summary>
        /// The last node's value and rate, or those of the start or of an anchor. The path keeps them while it waits.
        /// </summary>
        private Vector3 kept;
        private Vector3 keptRate;

        /// <summary>
        /// Where the curve to the next node begins, which can be elsewhere than where the path waits.
        /// </summary>
        private Vector3 curveBegin;
        private Vector3 curveBeginRate;

        public CurveRun(Timeline<CurveNode> path, Vector3 value)
        {
            this.path = path;
            Begin(value, Vector3.Zero);
        }

        public Vector3 Value { get; private set; }

        /// <summary>How fast the value changes, per second.</summary>
        public Vector3 Rate { get; private set; }

        public bool HasNodes => path.Count > 0;

        private bool HasNodeAhead => next < path.Count;

        /// <summary>Goes back before the first node, with a start value and rate.</summary>
        public void Begin(Vector3 value, Vector3 rate)
        {
            next = 0;
            Keep(value, rate);
            Value = value;
            Rate = rate;
        }

        /// <summary>Lets the first curve begin at a point, unless the path is at its first node at once.</summary>
        public void BeginCurveAt(Vector3 point)
        {
            if (HasNodeAhead && !path.HasNodeAtOnce)
            {
                curveBegin = point;
            }
        }

        public void MoveTo(int tick)
        {
            int ahead = path.FirstAhead(next, tick);
            if (ahead != next)
            {
                next = ahead;
                CurveNode reached = path[next - 1].Node;
                Keep(reached.Value, reached.Rate);
            }

            if (!HasNodeAhead || tick < path[next].Begin)
            {
                Value = kept;
                Rate = keptRate;
                return;
            }

            Stretch<CurveNode> stretch = path[next];
            int ticks = stretch.End - stretch.Begin;
            float seconds = ticks * CutsceneLimits.TICK;
            float share = (float)(tick - stretch.Begin) / ticks;
            var curve = new CubicCurve(
                curveBegin, curveBeginRate * seconds, stretch.Node.Value, stretch.Node.Rate * seconds);
            Value = curve.ValueAt(share);
            Rate = curve.RateAt(share) / seconds;
        }

        /// <summary>
        /// Is at a point now. The stretch to the next node is then the one that began there at rest, of which as much has
        /// passed as before. Without a node to come the point holds until the next move only.
        /// </summary>
        /// <param name="always">Whether to do it even when the path is not on its way to its first node.</param>
        public void Anchor(Vector3 point, bool always)
        {
            bool isOnFirstWay = next == 0 && HasNodeAhead;
            if (!always && !isOnFirstWay)
            {
                return;
            }

            Value = point;
            if (HasNodeAhead)
            {
                Keep(point, Vector3.Zero);
            }
        }

        private void Keep(Vector3 value, Vector3 rate)
        {
            kept = value;
            keptRate = rate;
            curveBegin = value;
            curveBeginRate = rate;
        }
    }
}
