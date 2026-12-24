using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>A map with a name and nothing in it, for whoever only needs a level to be somewhere.</summary>
    internal sealed class EmptyMap : IMap
    {
        public EmptyMap(string name) => Name = name;

        public string Name { get; }

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things { get; } =
            new[] { new Dictionary<string, string>() };

        public string ThingsText => string.Empty;

        public IReadOnlyList<Body> Bodies { get; } =
            new[] { new Body(Vector3.Zero, Vector3.Zero, Array.Empty<Solid>()) };

        public IReadOnlyList<Face> Faces => Array.Empty<Face>();

        public IReadOnlyList<FogBody> Fogs => Array.Empty<FogBody>();

        public ILightmaps Light() => throw new NotSupportedException("Nobody draws this map.");

        public ISight Sight() => throw new NotSupportedException("Nobody looks at this map.");

        public Vector3 LightAt(Vector3 place, Lights lights) => Vector3.Zero;
    }
}
