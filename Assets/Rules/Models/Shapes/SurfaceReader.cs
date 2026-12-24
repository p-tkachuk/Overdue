using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>Reads the surfaces of a model, one behind the other, and makes triangles of their strips.</summary>
    internal sealed class SurfaceReader
    {
        private const int CORNER = 12;
        private const int AT_DOWN = 4;
        private const int AT_PLACE = 8;

        private readonly byte[] file;
        private readonly ModelHeader header;

        // Where the next strip begins.
        private long at;

        private SurfaceReader(byte[] file, ModelHeader header)
        {
            this.file = file;
            this.header = header;
            at = header.Strips;
        }

        public static IReadOnlyList<ModelSurface> Read(byte[] file, ModelHeader header)
        {
            var reader = new SurfaceReader(file, header);
            var surfaces = new ModelSurface[header.SurfaceCount];
            for (int index = 0; index < surfaces.Length; index++)
            {
                surfaces[index] = reader.ReadSurface(BinaryPrimitives.ReadUInt16LittleEndian(
                    file.AsSpan(header.StripCounts + index * ModelHeader.STRIP_COUNT)));
            }

            return surfaces;
        }

        private ModelSurface ReadSurface(int stripCount)
        {
            var triangles = new SurfaceTriangles();
            for (int strip = 0; strip < stripCount; strip++)
            {
                ReadStrip(triangles);
            }

            return triangles.ToSurface();
        }

        private void ReadStrip(SurfaceTriangles triangles)
        {
            FormatGuard.RequireRange(file.Length, at, sizeof(int), "A strip");
            int written = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan((int)at));
            bool isFan = written < 0;
            long count = Math.Abs((long)written);
            at += sizeof(int);
            FormatGuard.RequireRange(file.Length, at, count * CORNER, "A strip");

            ModelCorner first = default;
            ModelCorner beforeLast = default;
            ModelCorner last = default;
            for (int index = 0; index < count; index++)
            {
                ModelCorner next = ReadCorner();
                if (index >= 2)
                {
                    AddTriangle(triangles, isFan ? first : beforeLast, last, next, !isFan && index % 2 != 0);
                }

                first = index == 0 ? next : first;
                beforeLast = last;
                last = next;
            }
        }

        // Of a strip every second triangle would show its back.
        private static void AddTriangle(
            SurfaceTriangles triangles, in ModelCorner one, in ModelCorner two, in ModelCorner three, bool isTurned)
        {
            if (isTurned)
            {
                triangles.Add(two, one, three);
            }
            else
            {
                triangles.Add(one, two, three);
            }
        }

        private ModelCorner ReadCorner()
        {
            int start = (int)at;
            at += CORNER;
            int place = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(start + AT_PLACE));
            if (place < 0 || place >= header.PlaceCount)
            {
                throw new InvalidDataException($"A strip has the place {place} of {header.PlaceCount}.");
            }

            return new ModelCorner(
                place, new Vector2(Floats.Number(file, start), Floats.Number(file, start + AT_DOWN)));
        }
    }
}
