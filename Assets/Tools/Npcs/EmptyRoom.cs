using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tools.Npcs
{
    /// <summary>
    /// A map with nothing in it and the same grey light everywhere, so that whoever is put into it is a part of a level
    /// like any other. Its walls are for the eye alone, and <see cref="ViewerRoom"/> builds them.
    /// </summary>
    internal sealed class EmptyRoom : IMap
    {
        // How much of white falls on somebody from all sides.
        private const float LIGHT = 0.55f;

        public string Name => "viewer_room";

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things { get; } =
            new[] { new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = "worldspawn" } };

        public string ThingsText => string.Empty;

        public IReadOnlyList<Body> Bodies { get; } =
            new[] { new Body(Vector3.Zero, Vector3.Zero, Array.Empty<Solid>()) };

        public IReadOnlyList<Face> Faces => Array.Empty<Face>();

        public IReadOnlyList<FogBody> Fogs => Array.Empty<FogBody>();

        public ILightmaps Light() => new NoLightmaps();

        public ISight Sight() => new OpenSight();

        public Vector3 LightAt(Vector3 place, Lights lights) => new Vector3(LIGHT);

        private sealed class NoLightmaps : ILightmaps
        {
            public IReadOnlyList<Face> Update(Lights lights) => Array.Empty<Face>();

            public void Paint(Face face, Span<byte> samples)
            {
            }
        }

        // All can be seen from everywhere, and there is no sky.
        private sealed class OpenSight : ISight
        {
            public bool LookFrom(Vector3 eye, ISet<int> open) => false;

            public bool CanSee(Face face) => true;

            public bool CanSee(Vector3 lowest, Vector3 highest) => true;

            public IReadOnlyList<SkyPiece> SkyWithin(IReadOnlyList<Plane> sides, Sky sky) => Array.Empty<SkyPiece>();
        }
    }
}
