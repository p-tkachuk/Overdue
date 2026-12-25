using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// A map of the things that a save was made with, each written as its keys and values in turn. The first one is the
    /// world. It has three bodies beside the world.
    /// </summary>
    internal sealed class SavedMap : IMap
    {
        private const int BODIES = 4;

        private readonly List<IReadOnlyDictionary<string, string>> things =
            new List<IReadOnlyDictionary<string, string>>();

        private readonly StringBuilder text = new StringBuilder();

        public SavedMap(params string[] world) => With(new[] { "classname", "worldspawn" }.Concat(world).ToArray());

        public string Name => "harbour";

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things => things;

        public string ThingsText => text.ToString();

        public IReadOnlyList<Body> Bodies { get; } = Enumerable.Range(0, BODIES)
            .Select(_ => new Body(Vector3.Zero, new Vector3(64f, 8f, 96f), Array.Empty<Solid>())).ToArray();

        public IReadOnlyList<Face> Faces => Array.Empty<Face>();

        public IReadOnlyList<FogBody> Fogs => Array.Empty<FogBody>();

        public SavedMap With(params string[] words)
        {
            things.Add(Enumerable.Range(0, words.Length / 2).ToDictionary(
                index => words[index * 2], index => words[index * 2 + 1], StringComparer.OrdinalIgnoreCase));
            text.Append("{\n");
            for (int index = 0; index < words.Length; index += 2)
            {
                text.Append($"\"{words[index]}\" \"{words[index + 1]}\"\n");
            }

            text.Append("}\n");
            return this;
        }

        public ILightmaps Light() => throw new NotSupportedException("Nobody draws this map.");

        public ISight Sight() => throw new NotSupportedException("Nobody looks at this map.");

        public Vector3 LightAt(Vector3 place, Lights lights) => throw new NotSupportedException("Nobody lights it.");
    }
}
