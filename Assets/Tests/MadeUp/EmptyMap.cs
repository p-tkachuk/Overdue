using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// A map with a name and nothing in it but some solids, for whoever only needs a level to be somewhere.
    /// </summary>
    internal sealed class EmptyMap : IMap
    {
        public EmptyMap(string name, params Solid[] solids)
        {
            Name = name;
            Bodies = new[]
            {
                new Body(
                    solids.Select(MadeUpSolids.LowestOf).DefaultIfEmpty().Aggregate(Vector3.Min),
                    solids.Select(MadeUpSolids.HighestOf).DefaultIfEmpty().Aggregate(Vector3.Max), solids),
            };
        }

        public string Name { get; }

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things { get; } =
            new[] { new Dictionary<string, string>() };

        /// <summary>What it is divided into; null for nothing.</summary>
        public IAreas DividedInto { get; set; }

        public string ThingsText => string.Empty;

        public IReadOnlyList<Body> Bodies { get; }

        public IReadOnlyList<Face> Faces => Array.Empty<Face>();

        public IReadOnlyList<FogBody> Fogs => Array.Empty<FogBody>();

        public ILightmaps Light() => throw new NotSupportedException("Nobody draws this map.");

        public ISight Sight() => throw new NotSupportedException("Nobody looks at this map.");

        public IAreas Areas() => DividedInto;

        public Vector3 LightAt(Vector3 place, Lights lights) => Vector3.Zero;
    }
}
