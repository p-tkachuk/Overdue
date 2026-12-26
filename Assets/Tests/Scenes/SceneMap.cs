using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>A map that has only bodies. The first is the map itself, which may get more solids.</summary>
    internal sealed class SceneMap : IMap
    {
        private readonly List<Body> bodies = new List<Body>();
        private readonly List<Solid> own = new List<Solid>();

        public SceneMap() => bodies.Add(BodyOf(own));

        public string Name => "stage";

        public IReadOnlyList<Body> Bodies => bodies;

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things => throw new NotSupportedException();

        public string ThingsText => throw new NotSupportedException();

        public IReadOnlyList<Face> Faces => throw new NotSupportedException();

        public IReadOnlyList<FogBody> Fogs => throw new NotSupportedException();

        public void Build(Solid solid)
        {
            own.Add(solid);
            bodies[0] = BodyOf(own);
        }

        /// <returns>The body's index.</returns>
        public int Add(Solid solid)
        {
            bodies.Add(BodyOf(new[] { solid }));
            return bodies.Count - 1;
        }

        public ILightmaps Light() => throw new NotSupportedException();

        public ISight Sight() => throw new NotSupportedException();

        public Vector3 LightAt(Vector3 place, Lights lights) => throw new NotSupportedException();

        private static Body BodyOf(IReadOnlyList<Solid> solids) => new Body(
            solids.Select(MadeUpSolids.LowestOf).DefaultIfEmpty().Aggregate(Vector3.Min),
            solids.Select(MadeUpSolids.HighestOf).DefaultIfEmpty().Aggregate(Vector3.Max), solids.ToArray());
    }
}
