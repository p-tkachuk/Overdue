using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Collision
{
    /// <summary>The solids of a map's body, made ready for being asked about.</summary>
    internal sealed class BodyShape
    {
        private readonly SolidShape[] solids;
        private readonly BoundsTree tree;

        /// <param name="mayTurn">Whether it can stand turned in a level.</param>
        public BodyShape(IReadOnlyList<Solid> solids, bool mayTurn)
        {
            this.solids = new SolidShape[solids.Count];
            double reach = 0;
            var bounds = new Bounds[solids.Count];
            for (int index = 0; index < solids.Count; index++)
            {
                var solid = new SolidShape(solids[index], mayTurn);
                this.solids[index] = solid;
                bounds[index] = solid.Bounds;
                MostSides = Math.Max(MostSides, solid.Sides.Length);
                foreach (Vector3d corner in solid.Corners)
                {
                    reach = Math.Max(reach, Math.Sqrt(Vector3d.Dot(corner, corner)));
                }
            }

            tree = new BoundsTree(bounds);
            BoundsAsTurned = new Bounds(new Vector3((float)-reach), new Vector3((float)reach));
        }

        /// <summary>The most sides that one of its solids has.</summary>
        public int MostSides { get; }

        /// <summary>Around all its solids, for one that is not turned.</summary>
        public Bounds Bounds => tree.Bounds;

        /// <summary>
        /// Around all its solids however it is turned about its own zero. Nothing for one that never is.
        /// </summary>
        public Bounds BoundsAsTurned { get; }

        /// <summary>Goes on to the next solid that a way comes near to before a time.</summary>
        /// <param name="position">Where to go on: 0 at first, and then as it was left.</param>
        /// <param name="path">In the coordinates of the body.</param>
        public bool FindNext(ref int position, in Path path, double until, out SolidShape solid)
        {
            bool isFound = tree.FindNext(ref position, path, until, out int index);
            solid = isFound ? solids[index] : null;
            return isFound;
        }
    }
}
