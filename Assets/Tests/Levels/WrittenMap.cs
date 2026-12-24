using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// A map of a few things, each written as its keys and values in turn: "classname", "crate", "angle", "90". What it
    /// is made of are blocks that stand upright. It has one body beside the world, "*1", which stops nobody.
    /// </summary>
    internal sealed class WrittenMap : IMap
    {
        private readonly List<IReadOnlyDictionary<string, string>> things =
            new List<IReadOnlyDictionary<string, string>>();

        private readonly List<Solid> world = new List<Solid>();

        private readonly List<Body> bodies = new List<Body>
        {
            null, new Body(Vector3.Zero, new Vector3(64f, 8f, 96f), Array.Empty<Solid>()),
        };

        /// <summary>The map with nothing in it but the world.</summary>
        public WrittenMap(string name = "nowhere")
        {
            Name = name;
            bodies[0] = new Body(Vector3.Zero, Vector3.Zero, world);
        }

        public string Name { get; }

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things =>
            things.Count > 0 ? things : new[] { Words("classname", "worldspawn") };

        public string ThingsText => string.Empty;

        public IReadOnlyList<Body> Bodies => bodies;

        public IReadOnlyList<Face> Faces => Array.Empty<Face>();

        public IReadOnlyList<FogBody> Fogs => Array.Empty<FogBody>();

        /// <summary>Puts one more thing into it. The first one has to be the world.</summary>
        public WrittenMap With(params string[] words)
        {
            if (things.Count == 0 && words[1] != "worldspawn")
            {
                things.Add(Words("classname", "worldspawn"));
            }

            things.Add(Words(words));
            return this;
        }

        /// <summary>Adds a block to the world.</summary>
        public WrittenMap WithBlock(Vector3 lowest, Vector3 highest, Matter matter = Matter.Solid)
        {
            world.Add(Block(lowest, highest, matter));
            return this;
        }

        /// <summary>Adds a floor from this height down, 1,000 units to every side.</summary>
        public WrittenMap WithFloor(float height, float depth = 64f) =>
            WithBlock(new Vector3(-1000f, -1000f, height - depth), new Vector3(1000f, 1000f, height));

        /// <summary>Adds a body of one block. The first is "*2".</summary>
        public WrittenMap WithBody(Vector3 lowest, Vector3 highest, Matter matter = Matter.Solid)
        {
            bodies.Add(new Body(lowest, highest, new[] { Block(lowest, highest, matter) }));
            return this;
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

        private static IReadOnlyDictionary<string, string> Words(params string[] words) =>
            Enumerable.Range(0, words.Length / 2).ToDictionary(
                index => words[index * 2], index => words[index * 2 + 1], StringComparer.OrdinalIgnoreCase);
    }
}
