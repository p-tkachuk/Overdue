using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Collision
{
    /// <summary>A flat side of a solid: the solid lies where dot(Normal, place) is at most Distance.</summary>
    internal readonly struct FlatSide
    {
        public readonly Vector3d Normal;
        public readonly double Distance;

        public FlatSide(in Vector3d normal, double distance)
        {
            Normal = normal;
            Distance = distance;
        }
    }

    /// <summary>A solid of a map's body, made ready for being asked about.</summary>
    internal sealed class SolidShape
    {
        /// <summary>
        /// How far a solid reaches where none of its sides ends it: farther than any map does, and still a number to
        /// reckon with.
        /// </summary>
        public const float WITHOUT_END = 1 << 20;

        private readonly Solid solid;

        /// <param name="mayTurn">Whether it can stand turned, as all can but those of the map itself.</param>
        public SolidShape(Solid solid, bool mayTurn)
        {
            this.solid = solid;
            Sides = new FlatSide[solid.Sides.Count];
            for (int index = 0; index < Sides.Length; index++)
            {
                Sides[index] = new FlatSide(solid.Sides[index].Normal, solid.Sides[index].Distance);
            }

            Bounds = BoundsOf(Sides);
            Corners = mayTurn ? CornerFinder.Find(Sides) : Array.Empty<Vector3d>();
        }

        public Matter Matter => solid.Matter;

        public FlatSide[] Sides { get; }

        /// <summary>
        /// What the sides that look along the axes leave of space. Not from the corners: for a box beside a solid that
        /// lacks such a side only the other sides count, and by them it can be in the solid beyond its corners.
        /// </summary>
        public Bounds Bounds { get; }

        /// <summary>Its corners; none for a solid that never turns.</summary>
        public IReadOnlyList<Vector3d> Corners { get; }

        /// <summary>The name of the picture on a side; null when it has none.</summary>
        public string PictureOf(int side) => solid.Sides[side].Picture;

        private static Bounds BoundsOf(FlatSide[] sides)
        {
            var lowest = new Vector3(-WITHOUT_END);
            var highest = new Vector3(WITHOUT_END);
            foreach (FlatSide side in sides)
            {
                Vector3 normal = side.Normal.ToSingle();
                var end = new Vector3((float)side.Distance);
                if (normal == Vector3.UnitX || normal == Vector3.UnitY || normal == Vector3.UnitZ)
                {
                    highest = Vector3.Min(highest, end * normal + (Vector3.One - normal) * WITHOUT_END);
                }
                else if (normal == -Vector3.UnitX || normal == -Vector3.UnitY || normal == -Vector3.UnitZ)
                {
                    lowest = Vector3.Max(lowest, end * normal - (Vector3.One + normal) * WITHOUT_END);
                }
            }

            return new Bounds(lowest, highest);
        }
    }
}
