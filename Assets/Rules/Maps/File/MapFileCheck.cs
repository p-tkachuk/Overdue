using System.Collections.Generic;
using System.IO;
using Overdue.Basics;

namespace Overdue.Maps
{
    /// <summary>Checks every index in a map's tables once.</summary>
    internal static class MapFileCheck
    {
        /// <exception cref="InvalidDataException">An index leads nowhere.</exception>
        public static void Check(MapFile map)
        {
            FormatGuard.Require(map.Bodies.Length > 0, "The map has no world.");
            CheckFaces(map);
            CheckTree(map);
            CheckLeaves(map);
            CheckSolids(map);
        }

        private static void CheckFaces(MapFile map)
        {
            foreach (FileFinish finish in map.Finishes)
            {
                Require(finish.Next < map.Finishes.Length, "A finish");
            }

            foreach (FileFace face in map.Faces)
            {
                RequireIndex(face.Finish, map.Finishes.Length, "A face's finish");
                RequireIndex(face.Plane, map.Planes.Length, "A face's plane");
            }

            foreach (FileBody body in map.Bodies)
            {
                RequireRange(map.Faces.Length, body.FirstFace, body.FaceCount, "A body's faces");
            }
        }

        // Nobody may walk down the tree for ever, so each node is reached once at most.
        private static void CheckTree(MapFile map)
        {
            var isReached = new bool[map.Nodes.Length];
            var ahead = new Stack<int>();
            foreach (FileNode node in map.Nodes)
            {
                RequireIndex(node.Plane, map.Planes.Length, "A node's plane");
                RequireRange(map.Faces.Length, node.FirstFace, node.FaceCount, "A node's faces");
                RequireChild(node.Front, map);
                RequireChild(node.Back, map);
            }

            foreach (FileBody body in map.Bodies)
            {
                if (map.Nodes.Length > 0 || body.Root < 0)
                {
                    RequireChild(body.Root, map);
                    ahead.Push(body.Root);
                }

                while (ahead.Count > 0)
                {
                    int node = ahead.Pop();
                    if (node < 0)
                    {
                        continue;
                    }

                    Require(!isReached[node], "The tree");
                    isReached[node] = true;
                    ahead.Push(map.Nodes[node].Front);
                    ahead.Push(map.Nodes[node].Back);
                }
            }
        }

        private static void CheckLeaves(MapFile map)
        {
            foreach (FileLeaf leaf in map.Leaves)
            {
                RequireRange(map.LeafFaces.Length, leaf.FirstFace, leaf.FaceCount, "A leaf's faces");
                RequireRange(map.LeafSolids.Length, leaf.FirstSolid, leaf.SolidCount, "A leaf's solids");
                Require(leaf.Cluster >= -1, "A leaf's cluster");
                if (map.Areas.Length > 0)
                {
                    RequireIndex(leaf.Area, map.Areas.Length, "A leaf's area");
                }
            }

            foreach (ushort face in map.LeafFaces)
            {
                RequireIndex(face, map.Faces.Length, "A leaf's face");
            }

            foreach (FileArea area in map.Areas)
            {
                RequireRange(map.Portals.Length, area.FirstPortal, area.PortalCount, "An area's portals");
            }

            foreach (FilePortal portal in map.Portals)
            {
                RequireIndex(portal.Area, map.Areas.Length, "A portal's area");
                Require(portal.Number >= 0, "A portal's number");
            }
        }

        private static void CheckSolids(MapFile map)
        {
            foreach (ushort solid in map.LeafSolids)
            {
                RequireIndex(solid, map.Solids.Length, "A leaf's solid");
            }

            foreach (FileSolid solid in map.Solids)
            {
                RequireRange(map.Sides.Length, solid.FirstSide, solid.SideCount, "A solid's sides");
            }

            foreach (FileSide side in map.Sides)
            {
                RequireIndex(side.Plane, map.Planes.Length, "A side's plane");
                Require(side.Finish >= -1 && side.Finish < map.Finishes.Length, "A side's finish");
            }
        }

        private static void RequireChild(int child, MapFile map)
        {
            if (child >= 0)
            {
                RequireIndex(child, map.Nodes.Length, "A node's child");
            }
            else
            {
                RequireIndex(-1L - child, map.Leaves.Length, "A node's leaf");
            }
        }

        private static void RequireIndex(long index, int count, string what) =>
            Require(index >= 0 && index < count, what);

        private static void RequireRange(int count, int first, int length, string what) =>
            Require(first >= 0 && length >= 0 && (long)first + length <= count, what);

        // Asked for every part of a map, so the message is only made when it is needed.
        private static void Require(bool isValid, string what)
        {
            if (!isValid)
            {
                throw new InvalidDataException($"{what} of the map leads nowhere.");
            }
        }
    }
}
