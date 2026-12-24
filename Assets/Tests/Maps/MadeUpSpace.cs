using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;

namespace Overdue.Tests
{
    /// <summary>
    /// How the space of a made-up map is divided into leaves, what can be seen from where, and the passages. The nodes of
    /// the map's faces stay in its file, behind those that divide the space.
    /// </summary>
    internal sealed class MadeUpSpace
    {
        private const int NODE_SIZE = 28;
        private const int PLANES = 1;
        private const int SIGHT = 3;
        private const int NODES = 4;
        private const int LEAVES = 8;
        private const int LEAF_FACES = 9;
        private const int BODIES = 13;
        private const int AREAS = 17;
        private const int PORTALS = 18;

        private readonly Part whole;

        public MadeUpSpace(Part whole)
        {
            this.whole = whole;
        }

        /// <summary>The clusters that can be seen from each cluster. Those left out see only themselves.</summary>
        public Dictionary<int, int[]> Sees { get; } = new Dictionary<int, int[]>();

        /// <summary>The passages: two areas, and the number of the passage between them.</summary>
        public List<(int One, int Other, int Number)> Passages { get; } = new List<(int, int, int)>();

        /// <summary>For how many clusters there are rows of sight; as many as there are if nothing is said.</summary>
        public int? Rows { get; set; }

        /// <summary>Damages the rows of sight.</summary>
        public Action<byte[]> Spoil { get; set; }

        public void WriteTo(byte[][] tables, int planeCount)
        {
            var cuts = new List<Cut>();
            var leaves = new List<Leaf>();
            Gather(whole, cuts, leaves);
            tables[PLANES] = tables[PLANES].Concat(MadeUpMap.Pack(writer => cuts.ForEach(cut =>
            {
                MadeUpMap.Write(writer, cut.Normal);
                writer.Write(cut.Distance);
                writer.Write(3);
            }))).ToArray();

            // The nodes of the faces are kept, but nothing leads there: they come after those of the cuts. What they lead
            // to moves with them; -1 and -2 are the first two leaves.
            byte[] ofFaces = (byte[])tables[NODES].Clone();
            for (int at = 0; at < ofFaces.Length; at += NODE_SIZE)
            {
                int back = BitConverter.ToInt32(ofFaces, at + 8);
                BitConverter.GetBytes(back < 0 ? -1 : back + cuts.Count).CopyTo(ofFaces, at + 8);
                BitConverter.GetBytes(-1).CopyTo(ofFaces, at + 4);
            }

            tables[NODES] = MadeUpMap.Pack(writer =>
            {
                for (int number = 0; number < cuts.Count; number++)
                {
                    writer.Write(planeCount + number);
                    writer.Write(Child(cuts[number].Front, cuts, leaves));
                    writer.Write(Child(cuts[number].Back, cuts, leaves));
                    writer.Write(new byte[16]);
                }

                writer.Write(ofFaces);
            });
            var leafFaces = new List<int>();
            tables[LEAVES] = MadeUpMap.Pack(writer => leaves.ForEach(leaf =>
            {
                writer.Write(leaf.Contents);
                writer.Write((short)leaf.Cluster);
                writer.Write((short)leaf.Area);
                WriteShorts(writer, leaf.Lowest);
                WriteShorts(writer, leaf.Highest);
                writer.Write((ushort)leafFaces.Count);
                writer.Write((ushort)leaf.Faces.Length);
                writer.Write(0);
                leafFaces.AddRange(leaf.Faces);
            }));
            tables[LEAF_FACES] = MadeUpMap.Pack(writer => leafFaces.ForEach(face => writer.Write((ushort)face)));
            // The world begins at the first cut.
            BitConverter.GetBytes(cuts.Count > 0 ? 0 : -1).CopyTo(tables[BODIES], 36);
            tables[SIGHT] = MakeSight(Rows ?? leaves.Max(leaf => leaf.Cluster) + 1);
            Spoil?.Invoke(tables[SIGHT]);
            WritePassages(tables, leaves.Max(leaf => leaf.Area) + 1);
        }

        private byte[] MakeSight(int clusters) => MadeUpMap.Pack(writer =>
        {
            var rows = new List<byte>();
            writer.Write(clusters);
            for (int cluster = 0; cluster < clusters; cluster++)
            {
                writer.Write(4 + clusters * 8 + rows.Count);
                writer.Write(4 + clusters * 8 + rows.Count);
                int[] seen = Sees.TryGetValue(cluster, out int[] all) ? all : new[] { cluster };
                var row = new byte[(clusters + 7) / 8];
                foreach (int other in seen)
                {
                    row[other / 8] |= (byte)(1 << other % 8);
                }

                for (int at = 0; at < row.Length; at++)
                {
                    rows.Add(row[at]);
                    if (row[at] == 0)
                    {
                        int first = at;
                        while (at + 1 < row.Length && row[at + 1] == 0)
                        {
                            at++;
                        }

                        rows.Add((byte)(at - first + 1));
                    }
                }
            }

            writer.Write(rows.ToArray());
        });

        private void WritePassages(byte[][] tables, int areas)
        {
            var portals = new List<(int Number, int Area)>();
            tables[AREAS] = MadeUpMap.Pack(writer =>
            {
                for (int area = 0; area < areas; area++)
                {
                    (int Number, int Area)[] own = Passages.Where(passage => passage.One == area)
                        .Select(passage => (passage.Number, passage.Other))
                        .Concat(Passages.Where(passage => passage.Other == area)
                            .Select(passage => (passage.Number, passage.One))).ToArray();
                    writer.Write(own.Length);
                    writer.Write(portals.Count);
                    portals.AddRange(own);
                }
            });
            tables[PORTALS] = MadeUpMap.Pack(writer => portals.ForEach(portal =>
            {
                writer.Write(portal.Number);
                writer.Write(portal.Area);
            }));
        }

        private static int Child(Part part, List<Cut> cuts, List<Leaf> leaves) =>
            part is Cut cut ? cuts.IndexOf(cut) : -1 - leaves.IndexOf((Leaf)part);

        private static void Gather(Part part, List<Cut> cuts, List<Leaf> leaves)
        {
            if (part is Cut cut)
            {
                cuts.Add(cut);
                Gather(cut.Front, cuts, leaves);
                Gather(cut.Back, cuts, leaves);
            }
            else
            {
                leaves.Add((Leaf)part);
            }
        }

        private static void WriteShorts(BinaryWriter writer, Vector3 point)
        {
            writer.Write((short)point.X);
            writer.Write((short)point.Y);
            writer.Write((short)point.Z);
        }

        /// <summary>A leaf, or a cut through the space.</summary>
        public abstract class Part
        {
        }

        /// <summary>A plane that divides the space in two.</summary>
        public sealed class Cut : Part
        {
            public Cut(Vector3 normal, float distance, Part front, Part back)
            {
                (Normal, Distance, Front, Back) = (normal, distance, front, back);
            }

            public Vector3 Normal { get; }

            public float Distance { get; }

            public Part Front { get; }

            public Part Back { get; }
        }

        public sealed class Leaf : Part
        {
            public Leaf(int cluster, int area, params int[] faces)
            {
                (Cluster, Area, Faces) = (cluster, area, faces);
            }

            public int Cluster { get; }

            public int Area { get; }

            /// <summary>The faces that belong to it.</summary>
            public int[] Faces { get; }

            /// <summary>0 for empty space, 1 for a wall, 32 for water.</summary>
            public int Contents { get; set; }

            public Vector3 Lowest { get; set; } = new Vector3(-4096);

            public Vector3 Highest { get; set; } = new Vector3(4096);
        }
    }
}
