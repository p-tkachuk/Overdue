using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>A plane: the points whose product with its normal is its distance.</summary>
    internal readonly struct FilePlane
    {
        public FilePlane(Vector3 normal, float distance)
        {
            Normal = normal;
            Distance = distance;
        }

        public Vector3 Normal { get; }

        public float Distance { get; }
    }

    /// <summary>
    /// A node of the tree. Of the space it stands for, what lies in front of its plane or on it belongs to one child,
    /// and the rest to the other. A child below zero is the leaf -1 - child.
    /// </summary>
    internal readonly struct FileNode
    {
        public FileNode(int plane, int front, int back, int firstFace, int faceCount)
        {
            Plane = plane;
            Front = front;
            Back = back;
            FirstFace = firstFace;
            FaceCount = faceCount;
        }

        public int Plane { get; }

        public int Front { get; }

        public int Back { get; }

        /// <summary>The faces of the world that lie on the plane, whichever way they look.</summary>
        public int FirstFace { get; }

        public int FaceCount { get; }
    }

    /// <summary>A piece of the map's space with nothing solid in it, or wholly inside something solid.</summary>
    internal readonly struct FileLeaf
    {
        public FileLeaf(
            int contents, int cluster, int area, Vector3 lowest, Vector3 highest, int firstFace, int faceCount,
            int firstSolid, int solidCount)
        {
            Contents = contents;
            Cluster = cluster;
            Area = area;
            Lowest = lowest;
            Highest = highest;
            FirstFace = firstFace;
            FaceCount = faceCount;
            FirstSolid = firstSolid;
            SolidCount = solidCount;
        }

        /// <summary>What fills it, as flags: 0 is air, 1 is solid.</summary>
        public int Contents { get; }

        /// <summary>-1 for none.</summary>
        public int Cluster { get; }

        public int Area { get; }

        public Vector3 Lowest { get; }

        public Vector3 Highest { get; }

        public int FirstFace { get; }

        public int FaceCount { get; }

        public int FirstSolid { get; }

        public int SolidCount { get; }
    }

    /// <summary>A part of the map that doors can shut off from others.</summary>
    internal readonly struct FileArea
    {
        public FileArea(int firstPortal, int portalCount)
        {
            FirstPortal = firstPortal;
            PortalCount = portalCount;
        }

        public int FirstPortal { get; }

        public int PortalCount { get; }
    }

    /// <summary>A way from an area to another one. The portals of one number open and shut together.</summary>
    internal readonly struct FilePortal
    {
        public FilePortal(int number, int area)
        {
            Number = number;
            Area = area;
        }

        public int Number { get; }

        public int Area { get; }
    }

    /// <summary>A body: the world, a door, a lift.</summary>
    internal readonly struct FileBody
    {
        public FileBody(Vector3 lowest, Vector3 highest, int root, int firstFace, int faceCount)
        {
            Lowest = lowest;
            Highest = highest;
            Root = root;
            FirstFace = firstFace;
            FaceCount = faceCount;
        }

        public Vector3 Lowest { get; }

        public Vector3 Highest { get; }

        /// <summary>The node its own tree begins with; below zero a leaf.</summary>
        public int Root { get; }

        public int FirstFace { get; }

        public int FaceCount { get; }
    }

    internal readonly struct FileFace
    {
        public FileFace(
            int plane, bool looksBack, IReadOnlyList<Vector3> outline, int finish, IReadOnlyList<byte> lamps,
            int lightOffset)
        {
            Plane = plane;
            LooksBack = looksBack;
            Outline = outline;
            Finish = finish;
            Lamps = lamps;
            LightOffset = lightOffset;
        }

        public int Plane { get; }

        /// <summary>Whether it looks against its plane's normal.</summary>
        public bool LooksBack { get; }

        /// <summary>Its corners, clockwise as seen from the front; at least three.</summary>
        public IReadOnlyList<Vector3> Outline { get; }

        public int Finish { get; }

        /// <summary>The numbers of the lamps that shine on it, each with a lightmap of its own; at most four.</summary>
        public IReadOnlyList<byte> Lamps { get; }

        /// <summary>Where its lightmaps begin in <see cref="MapFile.Light"/>; -1 for none.</summary>
        public int LightOffset { get; }
    }

    internal readonly struct FileFinish
    {
        public FileFinish(Vector4 across, Vector4 down, uint flags, string picture, int next)
        {
            Across = across;
            Down = down;
            Flags = flags;
            Picture = picture;
            Next = next;
        }

        /// <summary>
        /// A point's place on the picture, in pixels to the right: the product with X, Y and Z, and W added.
        /// </summary>
        public Vector4 Across { get; }

        /// <summary>The same downwards.</summary>
        public Vector4 Down { get; }

        public uint Flags { get; }

        /// <summary>The name of its picture as the map writes it, without folder and ending.</summary>
        public string Picture { get; }

        /// <summary>The finish whose picture is shown next; 0 or less for none.</summary>
        public int Next { get; }
    }

    internal readonly struct FileSolid
    {
        public FileSolid(int firstSide, int sideCount, int contents)
        {
            FirstSide = firstSide;
            SideCount = sideCount;
            Contents = contents;
        }

        public int FirstSide { get; }

        public int SideCount { get; }

        public int Contents { get; }
    }

    internal readonly struct FileSide
    {
        public FileSide(int plane, int finish)
        {
            Plane = plane;
            Finish = finish;
        }

        /// <summary>The plane that bounds the solid here, its normal outwards.</summary>
        public int Plane { get; }

        /// <summary>-1 for none.</summary>
        public int Finish { get; }
    }
}
