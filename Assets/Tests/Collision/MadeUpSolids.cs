using System;
using System.Linq;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>Solids as a map's file has them, with the sides along the axes that every one of them has.</summary>
    internal static class MadeUpSolids
    {
        /// <summary>A block, with one picture on all of its sides.</summary>
        public static Solid Block(
            Vector3 lowest, Vector3 highest, Matter matter = Matter.Solid, string picture = "textures/plain") =>
            new Solid(matter, Along(lowest, highest, picture));

        /// <summary>A floor that lies from here on down, 1,000 units to every side.</summary>
        public static Solid Floor(float height, string picture = "textures/floor") =>
            Block(new Vector3(-1000, -1000, height - 64), new Vector3(1000, 1000, height), Matter.Solid, picture);

        /// <summary>
        /// A ramp in a block. It rises from the block's lowest X to its highest. The side before it and that above it
        /// only touch its edges and have no picture.
        /// </summary>
        public static Solid Ramp(Vector3 lowest, Vector3 highest, string picture = "textures/ramp")
        {
            Vector3 size = highest - lowest;
            Vector3 up = Vector3.Normalize(new Vector3(-size.Z, 0, size.X));
            SolidSide[] sides = Along(lowest, highest, picture);
            sides[0] = new SolidSide(sides[0].Normal, sides[0].Distance, null);
            sides[5] = new SolidSide(sides[5].Normal, sides[5].Distance, null);
            return new Solid(
                Matter.Solid, sides.Append(new SolidSide(up, Vector3.Dot(up, lowest), "textures/slope")).ToArray());
        }

        public static Vector3 LowestOf(Solid solid) =>
            new Vector3(-DistanceOf(solid, 0), -DistanceOf(solid, 1), -DistanceOf(solid, 2));

        public static Vector3 HighestOf(Solid solid) =>
            new Vector3(DistanceOf(solid, 3), DistanceOf(solid, 4), DistanceOf(solid, 5));

        private static float DistanceOf(Solid solid, int side) => solid.Sides[side].Distance;

        // Three that look to lower numbers, and three that look to higher ones.
        private static SolidSide[] Along(Vector3 lowest, Vector3 highest, string picture) => new[]
        {
            new SolidSide(-Vector3.UnitX, -lowest.X, picture), new SolidSide(-Vector3.UnitY, -lowest.Y, picture),
            new SolidSide(-Vector3.UnitZ, -lowest.Z, picture), new SolidSide(Vector3.UnitX, highest.X, picture),
            new SolidSide(Vector3.UnitY, highest.Y, picture), new SolidSide(Vector3.UnitZ, highest.Z, picture),
        };
    }
}
