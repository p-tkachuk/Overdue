using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;

namespace Overdue.Tests
{
    /// <summary>
    /// The solids of a made-up map, and the leaves that name them. Each body that has leaves here gets a tree of its own
    /// for them.
    /// </summary>
    internal sealed class MadeUpFileSolids
    {
        private const int PLANES = 1;
        private const int NODES = 4;
        private const int LEAVES = 8;
        private const int LEAF_SOLIDS = 10;
        private const int BODIES = 13;
        private const int SOLIDS = 14;
        private const int SIDES = 15;

        private const int PLANE_SIZE = 20;
        private const int NODE_SIZE = 28;
        private const int LEAF_SIZE = 28;
        private const int BODY_SIZE = 48;
        private const int ROOT_OF_BODY = 36;

        private readonly List<(int Contents, (Vector3 Normal, float Distance, int Finish)[] Sides)> solids =
            new List<(int, (Vector3, float, int)[])>();
        private readonly SortedDictionary<int, int[][]> leaves = new SortedDictionary<int, int[][]>();

        public int LastBody => leaves.Keys.DefaultIfEmpty().Max();

        /// <param name="sides">Each with the number of its finish, or -1 for none.</param>
        /// <returns>The solid's number.</returns>
        public int Add(int contents, params (Vector3 Normal, float Distance, int Finish)[] sides)
        {
            solids.Add((contents, sides));
            return solids.Count - 1;
        }

        /// <summary>Gives a body its leaves, each by the numbers of the solids that reach into it.</summary>
        public void SetLeaves(int body, params int[][] ofBody) => leaves[body] = ofBody;

        public void WriteTo(byte[][] tables)
        {
            int planeCount = tables[PLANES].Length / PLANE_SIZE;
            tables[PLANES] = Longer(tables[PLANES], writer =>
            {
                foreach ((Vector3 normal, float distance, _) in solids.SelectMany(solid => solid.Sides))
                {
                    MadeUpMap.Write(writer, normal);
                    writer.Write(distance);
                    writer.Write(3);
                }
            });
            tables[SIDES] = Longer(null, writer =>
            {
                foreach ((_, _, int finish) in solids.SelectMany(solid => solid.Sides))
                {
                    writer.Write((ushort)planeCount++);
                    writer.Write((short)finish);
                }
            });
            int first = 0;
            tables[SOLIDS] = Longer(null, writer =>
            {
                foreach ((int contents, (Vector3, float, int)[] sides) in solids)
                {
                    writer.Write(first);
                    writer.Write(sides.Length);
                    writer.Write(contents);
                    first += sides.Length;
                }
            });
            foreach (KeyValuePair<int, int[][]> body in leaves)
            {
                WriteTree(tables, body.Key, body.Value);
            }
        }

        // Each node has a leaf in front, and behind it the next node or the last leaf.
        private static void WriteTree(byte[][] tables, int body, int[][] ofBody)
        {
            int leaf = tables[LEAVES].Length / LEAF_SIZE;
            int node = tables[NODES].Length / NODE_SIZE;
            foreach (int[] numbers in ofBody)
            {
                int named = (tables[LEAF_SOLIDS]?.Length ?? 0) / sizeof(ushort);
                tables[LEAF_SOLIDS] = Longer(
                    tables[LEAF_SOLIDS], writer => Array.ForEach(numbers, number => writer.Write((ushort)number)));
                tables[LEAVES] = Longer(tables[LEAVES], writer =>
                {
                    writer.Write(0);
                    writer.Write((short)-1);
                    writer.Write(new byte[18]);
                    writer.Write((ushort)named);
                    writer.Write((ushort)numbers.Length);
                });
            }

            tables[NODES] = Longer(tables[NODES], writer =>
            {
                for (int index = 0; index < ofBody.Length - 1; index++)
                {
                    writer.Write(0);
                    writer.Write(-1 - (leaf + index));
                    writer.Write(index < ofBody.Length - 2 ? node + index + 1 : -1 - (leaf + index + 1));
                    writer.Write(new byte[16]);
                }
            });
            BitConverter.GetBytes(ofBody.Length > 1 ? node : -1 - leaf)
                .CopyTo(tables[BODIES], body * BODY_SIZE + ROOT_OF_BODY);
        }

        private static byte[] Longer(byte[] table, Action<BinaryWriter> write) =>
            (table ?? Array.Empty<byte>()).Concat(MadeUpMap.Pack(write)).ToArray();
    }
}
