using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>A map that has only bodies.</summary>
    internal sealed class MapToPointIn : IMap
    {
        private readonly List<Body> bodies = new List<Body>();

        public MapToPointIn(Solid[] solids) => Add(solids);

        public string Name => "madeup";

        public IReadOnlyList<Body> Bodies => bodies;

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things => throw new NotSupportedException();

        public string ThingsText => throw new NotSupportedException();

        public IReadOnlyList<Face> Faces => throw new NotSupportedException();

        public IReadOnlyList<FogBody> Fogs => throw new NotSupportedException();

        /// <returns>The body's index.</returns>
        public int Add(params Solid[] solids)
        {
            IEnumerable<Vector3> lowest = solids.Select(SolidsToPointAt.LowestOf).DefaultIfEmpty();
            IEnumerable<Vector3> highest = solids.Select(SolidsToPointAt.HighestOf).DefaultIfEmpty();
            bodies.Add(new Body(lowest.Aggregate(Vector3.Min), highest.Aggregate(Vector3.Max), solids));
            return bodies.Count - 1;
        }

        public ILightmaps Light() => throw new NotSupportedException();

        public ISight Sight() => throw new NotSupportedException();

        public Vector3 LightAt(Vector3 place, Lights lights) => throw new NotSupportedException();
    }
}
