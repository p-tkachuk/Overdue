using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>What a model's file has: everything about a model but how it looks and what its face does.</summary>
    internal sealed class Shape
    {
        // About what the objects around the arrays take up.
        private const int OBJECTS = 1000;

        // The bytes of a corner of a surface.
        private const int CORNER = 32;

        private readonly TriangleTable triangles;

        /// <param name="triangles">Those that the spots are on.</param>
        /// <param name="framesSize">The bytes of the frames and of all that belongs to them.</param>
        public Shape(
            IFrames frames, long framesSize, IReadOnlyList<ModelSurface> surfaces, IReadOnlyList<Sequence> sequences,
            TriangleTable triangles, SpotTable spots)
        {
            this.triangles = triangles;
            Frames = frames;
            Surfaces = surfaces;
            Sequences = sequences;
            Spots = spots;
            Size = OBJECTS + framesSize + triangles.Size + surfaces.Sum(
                one => (long)one.Corners.Count * CORNER + (long)one.Triangles.Count * sizeof(int));
        }

        public IFrames Frames { get; }

        public IReadOnlyList<ModelSurface> Surfaces { get; }

        public IReadOnlyList<Sequence> Sequences { get; }

        public SpotTable Spots { get; }

        /// <summary>In bytes.</summary>
        public long Size { get; }

        public Spot SpotAt(int spot, Moment moment, in Standing standing) => new Spot(
            CornerAt(spot, 0, moment, standing), CornerAt(spot, 1, moment, standing),
            CornerAt(spot, 2, moment, standing));

        private Vector3 CornerAt(int triangle, int corner, Moment moment, in Standing standing) => standing.InMap(
            Frames.PlaceAt(triangles.Corners[triangle * TriangleTable.CORNERS + corner], moment));
    }
}
