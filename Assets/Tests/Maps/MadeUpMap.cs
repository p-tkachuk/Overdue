using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;

namespace Overdue.Tests
{
    /// <summary>
    /// Builds the file of a small map. The faces of the world come first, and those that light is looked for on from the
    /// top down: the tree has a node for each plane of them, in their order, each behind the one before.
    /// </summary>
    internal sealed class MadeUpMap
    {
        private const int TABLES = 19;

        private readonly List<byte[]> finishes = new List<byte[]>();
        private readonly List<(int Body, int Finish, Vector3[] Outline, byte[] Lamps, int Light)> faces =
            new List<(int, int, Vector3[], byte[], int)>();

        /// <summary>What it writes about its things.</summary>
        public string Things { get; set; } = "{ \"classname\" \"worldspawn\" }";

        /// <summary>The samples of its lightmaps.</summary>
        public byte[] Light { get; set; } = new byte[0];

        /// <summary>The box of each body, for those that need one.</summary>
        public Dictionary<int, (Vector3 Lowest, Vector3 Highest)> Boxes { get; } =
            new Dictionary<int, (Vector3, Vector3)>();

        /// <summary>Where the plane of a face looks to, for those whose plane does not fit their outline.</summary>
        public Dictionary<int, Vector3> Fronts { get; } = new Dictionary<int, Vector3>();

        /// <summary>How the space is divided, for tests of what can be seen; null for one that is not.</summary>
        public MadeUpSpace Space { get; set; }

        /// <summary>What its bodies are made of; null for nothing.</summary>
        public MadeUpFileSolids Solids { get; set; }

        /// <summary>
        /// Adds a finish. If nothing else is said, a pixel is a unit, across goes to +X and down to -Y.
        /// </summary>
        /// <returns>Its number.</returns>
        public int AddFinish(string picture, uint flags = 0, Vector4? across = null, Vector4? down = null, int next = -1)
        {
            finishes.Add(Pack(writer =>
            {
                Write(writer, across ?? new Vector4(1, 0, 0, 0));
                Write(writer, down ?? new Vector4(0, -1, 0, 0));
                writer.Write(flags);
                writer.Write(0);
                writer.Write(Encoding.ASCII.GetBytes(picture.PadRight(32, '\0')));
                writer.Write(next);
            }));
            return finishes.Count - 1;
        }

        /// <summary>Adds a face by its corners, clockwise as seen from its front.</summary>
        /// <returns>Its number.</returns>
        public int AddFace(int finish, Vector3[] outline, byte[] lamps = null, int light = -1, int body = 0)
        {
            if (faces.Count > 0 && faces[faces.Count - 1].Body > body)
            {
                throw new ArgumentException("The faces of one body follow each other.");
            }

            faces.Add((body, finish, outline, lamps ?? new byte[0], light));
            return faces.Count - 1;
        }

        /// <summary>A floor at a height, seen from above.</summary>
        public static Vector3[] Floor(float left, float bottom, float right, float top, float height = 0) => new[]
        {
            new Vector3(left, bottom, height), new Vector3(left, top, height), new Vector3(right, top, height),
            new Vector3(right, bottom, height),
        };

        /// <summary>The same as a ceiling, seen from below.</summary>
        public static Vector3[] Ceiling(float left, float bottom, float right, float top, float height) =>
            Floor(left, bottom, right, top, height).Reverse().ToArray();

        // From all corners, as an outline can turn inwards at any of them.
        private static Vector3 FrontOf(Vector3[] outline)
        {
            Vector3 sum = Vector3.Zero;
            for (int corner = 1; corner < outline.Length - 1; corner++)
            {
                sum += Vector3.Cross(outline[corner + 1] - outline[0], outline[corner] - outline[0]);
            }

            return Vector3.Normalize(sum);
        }

        public byte[] ToFile()
        {
            var tables = new byte[TABLES][];
            // The first one is for edge 0.
            var points = new List<Vector3> { Vector3.Zero };
            var outlines = new List<int>();
            // Each side is walked from its first point to its second one, or for every other side the other way round.
            // There is no way to walk edge 0 backwards, so nobody uses it.
            var edges = new List<(int From, int To)> { (0, 0) };
            var planes = new List<(Vector3 Normal, float Distance)>();
            var nodes = new List<(int Plane, int First, int Count)>();
            int bodies = new[]
            {
                faces.Select(face => face.Body).DefaultIfEmpty().Max(), Boxes.Keys.DefaultIfEmpty().Max(),
                Solids?.LastBody ?? 0,
            }.Max() + 1;

            tables[6] = Pack(writer =>
            {
                for (int number = 0; number < faces.Count; number++)
                {
                    (int body, int finish, Vector3[] outline, byte[] lamps, int light) = faces[number];
                    Vector3 front = Fronts.TryGetValue(number, out Vector3 other) ? other : FrontOf(outline);
                    bool looksBack = front.X + front.Y + front.Z < 0;
                    var plane = (Normal: looksBack ? -front : front, Distance: 0f);
                    plane.Distance = Vector3.Dot(plane.Normal, outline[0]);
                    if (planes.Count == 0 || planes[planes.Count - 1] != plane)
                    {
                        planes.Add(plane);
                        nodes.Add((planes.Count - 1, number, 0));
                    }

                    if (body == 0)
                    {
                        nodes[nodes.Count - 1] = (planes.Count - 1, nodes[nodes.Count - 1].First, nodes[nodes.Count - 1].Count + 1);
                    }

                    writer.Write((ushort)(planes.Count - 1));
                    writer.Write((short)(looksBack ? 1 : 0));
                    writer.Write(outlines.Count);
                    writer.Write((short)outline.Length);
                    writer.Write((short)finish);
                    writer.Write(lamps.Concat(Enumerable.Repeat((byte)255, 4)).Take(4).ToArray());
                    writer.Write(light);
                    for (int corner = 0; corner < outline.Length; corner++)
                    {
                        int from = points.Count + corner;
                        int to = points.Count + (corner + 1) % outline.Length;
                        bool isBackwards = corner % 2 == 1;
                        outlines.Add(isBackwards ? -edges.Count : edges.Count);
                        edges.Add(isBackwards ? (to, from) : (from, to));
                    }

                    points.AddRange(outline);
                }
            });

            tables[0] = Encoding.GetEncoding(28591).GetBytes(Things + "\0");
            tables[1] = Pack(writer => planes.ForEach(plane =>
            {
                Write(writer, plane.Normal);
                writer.Write(plane.Distance);
                int axis = plane.Normal.X == 1 ? 0 : plane.Normal.Y == 1 ? 1 : plane.Normal.Z == 1 ? 2 : 3;
                writer.Write(axis);
            }));
            tables[2] = Pack(writer => points.ForEach(point => Write(writer, point)));
            tables[4] = Pack(writer =>
            {
                for (int number = 0; number < nodes.Count; number++)
                {
                    writer.Write(nodes[number].Plane);
                    writer.Write(-2);
                    writer.Write(number + 1 < nodes.Count ? number + 1 : -1);
                    writer.Write(new byte[12]);
                    writer.Write((ushort)(nodes[number].Count == 0 ? 0 : nodes[number].First));
                    writer.Write((ushort)nodes[number].Count);
                }
            });
            tables[5] = finishes.SelectMany(finish => finish).ToArray();
            tables[7] = Light;
            // A solid leaf and an empty one.
            tables[8] = Pack(writer =>
            {
                writer.Write(1);
                writer.Write(new byte[24]);
                writer.Write(new byte[28]);
            });
            tables[11] = Pack(writer => edges.ForEach(edge =>
            {
                writer.Write((ushort)edge.From);
                writer.Write((ushort)edge.To);
            }));
            tables[12] = Pack(writer => outlines.ForEach(writer.Write));
            tables[13] = Pack(writer =>
            {
                for (int body = 0; body < bodies; body++)
                {
                    Boxes.TryGetValue(body, out (Vector3 Lowest, Vector3 Highest) box);
                    Write(writer, box.Lowest);
                    Write(writer, box.Highest);
                    Write(writer, Vector3.Zero);
                    writer.Write(body == 0 && nodes.Count > 0 ? 0 : -1);
                    writer.Write(faces.FindIndex(face => face.Body == body) is var first && first < 0 ? 0 : first);
                    writer.Write(faces.Count(face => face.Body == body));
                }
            });
            tables[17] = new byte[8];
            Space?.WriteTo(tables, planes.Count);
            Solids?.WriteTo(tables);
            return Join(tables);
        }

        private static byte[] Join(byte[][] tables) => Pack(writer =>
        {
            writer.Write(Encoding.ASCII.GetBytes("IBSP"));
            writer.Write(38);
            int offset = 8 + TABLES * 8;
            foreach (byte[] table in tables)
            {
                writer.Write(offset);
                writer.Write(table?.Length ?? 0);
                offset += table?.Length ?? 0;
            }

            foreach (byte[] table in tables)
            {
                writer.Write(table ?? new byte[0]);
            }
        });

        internal static void Write(BinaryWriter writer, Vector3 point)
        {
            writer.Write(point.X);
            writer.Write(point.Y);
            writer.Write(point.Z);
        }

        private static void Write(BinaryWriter writer, Vector4 axis)
        {
            Write(writer, new Vector3(axis.X, axis.Y, axis.Z));
            writer.Write(axis.W);
        }

        internal static byte[] Pack(Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            write(writer);
            writer.Flush();
            return stream.ToArray();
        }
    }
}
