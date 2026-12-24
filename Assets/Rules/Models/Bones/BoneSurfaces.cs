using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>Reads the surfaces of a model with bones, which divide its triangles among them.</summary>
    internal sealed class BoneSurfaces
    {
        // The colour of a corner that has none of its own and takes the light.
        private const byte LIT_RED = 51;
        private const byte LIT_GREEN = 102;
        private const byte LIT_BLUE = 229;

        // In a corner's four bytes, behind red.
        private const int AT_GREEN = 1;
        private const int AT_BLUE = 2;
        private const int AT_ALPHA = 3;

        private const float FULL = 255f;

        private readonly byte[] file;
        private readonly BoneHeader header;
        private readonly TriangleTable triangles;

        private BoneSurfaces(byte[] file, BoneHeader header, TriangleTable triangles)
        {
            this.file = file;
            this.header = header;
            this.triangles = triangles;
        }

        public static IReadOnlyList<ModelSurface> Read(byte[] file, BoneHeader header, TriangleTable triangles) =>
            new BoneSurfaces(file, header, triangles).ReadAll();

        private IReadOnlyList<ModelSurface> ReadAll()
        {
            var surfaces = new ModelSurface[header.SurfaceCount];
            int first = 0;
            for (int index = 0; index < surfaces.Length; index++)
            {
                int count = BinaryPrimitives.ReadInt32LittleEndian(
                    file.AsSpan(header.Surfaces + index * BoneHeader.SURFACE));
                FormatGuard.RequireRange(triangles.Count, first, count, "A surface");
                surfaces[index] = ReadSurface(first, count);
                first += count;
            }

            return surfaces;
        }

        private ModelSurface ReadSurface(int first, int count)
        {
            var surface = new SurfaceTriangles();
            for (int triangle = first; triangle < first + count; triangle++)
            {
                int corner = triangle * TriangleTable.CORNERS;
                surface.Add(ReadCorner(corner), ReadCorner(corner + 1), ReadCorner(corner + 2));
            }

            return surface.ToSurface();
        }

        private ModelCorner ReadCorner(int corner)
        {
            int place = triangles.Corners[corner];
            int point = header.Points + corner * BoneHeader.POINT;
            var onPicture = new Vector2(Floats.Number(file, point), Floats.Number(file, point + Floats.NUMBER));
            if (!header.HasColors)
            {
                return new ModelCorner(place, onPicture);
            }

            int color = header.Colors + corner * BoneHeader.COLOR;
            return new ModelCorner(place, onPicture, file[color + AT_ALPHA] / FULL, ColorAt(color));
        }

        private Vector3? ColorAt(int at)
        {
            byte red = file[at];
            byte green = file[at + AT_GREEN];
            byte blue = file[at + AT_BLUE];
            bool isLit = red == LIT_RED && green == LIT_GREEN && blue == LIT_BLUE;
            return isLit ? (Vector3?)null : new Vector3(red / FULL, green / FULL, blue / FULL);
        }
    }
}
