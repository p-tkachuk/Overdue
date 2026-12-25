using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// A map made of blocks that stand upright: the world, and bodies of one block each. It says nothing about things;
    /// a <see cref="MoverLevel"/> puts them into the level itself.
    /// </summary>
    internal sealed class MoverMap : IMap
    {
        private readonly List<Solid> world = new List<Solid>();
        private readonly List<Body> bodies = new List<Body>();

        public MoverMap()
        {
            bodies.Add(new Body(Vector3.Zero, Vector3.Zero, world));
        }

        public string Name => "nowhere";

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things { get; } =
            new[] { new Dictionary<string, string> { ["classname"] = "worldspawn" } };

        public string ThingsText => string.Empty;

        public IReadOnlyList<Body> Bodies => bodies;

        public IReadOnlyList<Face> Faces => Array.Empty<Face>();

        public IReadOnlyList<FogBody> Fogs => Array.Empty<FogBody>();

        /// <summary>Adds a block to the world.</summary>
        public void AddBlock(Vector3 lowest, Vector3 highest, Matter matter = Matter.Solid) =>
            world.Add(Block(lowest, highest, matter));

        /// <summary>Adds a body of one block.</summary>
        /// <returns>Its index.</returns>
        public int AddBody(Vector3 lowest, Vector3 highest, Matter matter = Matter.Solid)
        {
            bodies.Add(new Body(lowest, highest, new[] { Block(lowest, highest, matter) }));
            return bodies.Count - 1;
        }

        public ILightmaps Light() => throw new NotSupportedException("Nobody draws this map.");

        public ISight Sight() => throw new NotSupportedException("Nobody looks at this map.");

        public Vector3 LightAt(Vector3 place, Lights lights) => throw new NotSupportedException("Nobody lights it.");

        /// <summary>The corners of a block of such a map.</summary>
        public static (Vector3 Lowest, Vector3 Highest) CornersOf(Solid block) => (
            -new Vector3(block.Sides[0].Distance, block.Sides[1].Distance, block.Sides[2].Distance),
            new Vector3(block.Sides[3].Distance, block.Sides[4].Distance, block.Sides[5].Distance));

        private static Solid Block(Vector3 lowest, Vector3 highest, Matter matter) => new Solid(matter, new[]
        {
            new SolidSide(-Vector3.UnitX, -lowest.X, null), new SolidSide(-Vector3.UnitY, -lowest.Y, null),
            new SolidSide(-Vector3.UnitZ, -lowest.Z, null), new SolidSide(Vector3.UnitX, highest.X, null),
            new SolidSide(Vector3.UnitY, highest.Y, null), new SolidSide(Vector3.UnitZ, highest.Z, null),
        });
    }
}
