using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>What a model's file has: everything about a model but how it looks.</summary>
    internal sealed class Shape
    {
        // About what the objects around the arrays take up.
        private const int OBJECTS = 1000;

        private const int CORNER = 12;

        private readonly TriangleTable triangles;

        private Shape(byte[] file, ModelHeader header, NormalTable normals)
        {
            triangles = TriangleTable.Read(file, header);
            Spots = SpotTable.Read(file, header);
            Surfaces = SurfaceReader.Read(file, header);
            Sequences = SequenceReader.Read(file, header);
            Frames = Frames.Of(file, header, normals, new TriangleNormals(triangles));
            Pictures = Enumerable.Range(0, header.SurfaceCount).Select(index => GameText.ReadFixed(
                file, header.Pictures + index * ModelHeader.PICTURE_NAME, ModelHeader.PICTURE_NAME)).ToArray();
            Size = OBJECTS + file.LongLength + triangles.Size + Surfaces.Sum(
                one => (long)one.Corners.Count * CORNER + (long)one.Triangles.Count * sizeof(int));
        }

        public IReadOnlyList<ModelSurface> Surfaces { get; }

        /// <summary>The name of a picture for each surface, without a folder.</summary>
        public IReadOnlyList<string> Pictures { get; }

        public IReadOnlyList<Sequence> Sequences { get; }

        public SpotTable Spots { get; }

        public Frames Frames { get; }

        /// <summary>In bytes.</summary>
        public long Size { get; }

        /// <summary>Keeps the file, as the frames stay in it.</summary>
        /// <exception cref="System.IO.InvalidDataException">The file is damaged.</exception>
        public static Shape Read(byte[] file, NormalTable normals) =>
            new Shape(file, ModelHeader.Read(file), normals);

        public Spot SpotAt(int spot, Moment moment, in Standing standing) => new Spot(
            CornerAt(spot, 0, moment, standing), CornerAt(spot, 1, moment, standing),
            CornerAt(spot, 2, moment, standing));

        private Vector3 CornerAt(int triangle, int corner, Moment moment, in Standing standing) => standing.InMap(
            Frames.PlaceAt(triangles.Corners[triangle * TriangleTable.CORNERS + corner], moment));
    }
}
