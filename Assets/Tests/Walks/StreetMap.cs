using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// A map that has only bodies. The first is the map itself, which may get more solids at any time.
    /// </summary>
    internal sealed class StreetMap : IMap
    {
        private readonly List<Body> bodies = new List<Body> { null };
        private readonly List<Solid> own = new List<Solid>();

        public string Name => "street";

        public IReadOnlyList<Body> Bodies => bodies;

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things => throw new NotSupportedException();

        public string ThingsText => throw new NotSupportedException();

        public IReadOnlyList<Face> Faces => throw new NotSupportedException();

        public IReadOnlyList<FogBody> Fogs => throw new NotSupportedException();

        public void Build(params Solid[] solids)
        {
            own.AddRange(solids);
            bodies[0] = BodyOf(own.ToArray());
        }

        /// <returns>The body's index.</returns>
        public int Add(params Solid[] solids)
        {
            bodies.Add(BodyOf(solids));
            return bodies.Count - 1;
        }

        public ILightmaps Light() => throw new NotSupportedException();

        public ISight Sight() => throw new NotSupportedException();

        public Vector3 LightAt(Vector3 place, Lights lights) => throw new NotSupportedException();

        private static Body BodyOf(Solid[] solids) => new Body(
            solids.Select(MadeUpSolids.LowestOf).DefaultIfEmpty().Aggregate(Vector3.Min),
            solids.Select(MadeUpSolids.HighestOf).DefaultIfEmpty().Aggregate(Vector3.Max), solids);
    }
}
