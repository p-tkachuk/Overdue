using System;
using System.IO;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Maps
{
    /// <summary>Reads a map's file into its tables, and checks them.</summary>
    internal static class MapFileReader
    {
        private const string MARK = "IBSP";
        private const int VERSION = 38;
        private const int TABLE_COUNT = 19;
        private const int FIRST_ENTRY = 8;
        private const int ENTRY_SIZE = 8;
        private const int LAMP_COUNT = 4;
        private const byte NO_LAMP = 255;
        private const int NAME_LENGTH = 32;

        private const int NO_LIGHT = -1;

        // Real maps end at 4,096 units. What is cut into pieces must not be cut for ever if its file is damaged.
        private const float FARTHEST = 8192f;

        private enum Table
        {
            Things = 0,
            Planes = 1,
            Points = 2,
            Sight = 3,
            Nodes = 4,
            Finishes = 5,
            Faces = 6,
            Light = 7,
            Leaves = 8,
            LeafFaces = 9,
            LeafSolids = 10,
            Edges = 11,
            Outlines = 12,
            Bodies = 13,
            Solids = 14,
            Sides = 15,
            Areas = 17,
            Portals = 18,
        }

        /// <exception cref="InvalidDataException">It is no map, or a damaged one.</exception>
        public static MapFile Read(byte[] file)
        {
            FormatGuard.Require(
                file.Length >= FIRST_ENTRY + TABLE_COUNT * ENTRY_SIZE, "The map is too short to be one.");
            FormatGuard.Require(GameText.ReadFixed(file, 0, MARK.Length) == MARK, "The file is no map.");
            int version = BitConverter.ToInt32(file, MARK.Length);
            FormatGuard.Require(version == VERSION, $"The map is of version {version}.");

            Vector3[] points = ReadAll(file, Table.Points, 12, Place);
            (int From, int To)[] edges = ReadAll(
                file, Table.Edges, 4, (data, at) => ((int)Short(data, at), (int)Short(data, at + 2)));
            int[] outlines = ReadAll(file, Table.Outlines, 4, BitConverter.ToInt32);
            int cornersLeft = outlines.Length;
            Vector3 CornerAt(long index)
            {
                // No two faces share a part of this table, so a damaged file cannot have more corners than it has.
                FormatGuard.Require(cornersLeft-- > 0, "The map's faces have too many corners.");
                RequireIndex(index, outlines.Length, "An outline");
                int edge = outlines[index];
                RequireIndex(Math.Abs((long)edge), edges.Length, "An edge");
                int point = edge >= 0 ? edges[edge].From : edges[-edge].To;
                RequireIndex(point, points.Length, "A point");
                return points[point];
            }

            string thingsText = GameText.ENCODING.GetString(Copy(file, Table.Things)).Split('\0')[0];
            var map = new MapFile
            {
                Things = ThingsText.Read(thingsText),
                ThingsText = thingsText,
                Planes = ReadAll(
                    file, Table.Planes, 20, (data, at) => new FilePlane(Point(data, at), Single(data, at + 12))),
                Nodes = ReadAll(file, Table.Nodes, 28, (data, at) => new FileNode(
                    Int(data, at), Int(data, at + 4), Int(data, at + 8), Short(data, at + 24), Short(data, at + 26))),
                Leaves = ReadAll(file, Table.Leaves, 28, (data, at) => new FileLeaf(
                    Int(data, at), BitConverter.ToInt16(data, at + 4), BitConverter.ToInt16(data, at + 6),
                    ShortPoint(data, at + 8), ShortPoint(data, at + 14), Short(data, at + 20), Short(data, at + 22),
                    Short(data, at + 24), Short(data, at + 26))),
                LeafFaces = ReadAll(file, Table.LeafFaces, 2, Short),
                LeafSolids = ReadAll(file, Table.LeafSolids, 2, Short),
                Sight = Copy(file, Table.Sight),
                Areas = ReadAll(file, Table.Areas, 8, (data, at) => new FileArea(Int(data, at + 4), Int(data, at))),
                Portals = ReadAll(
                    file, Table.Portals, 8, (data, at) => new FilePortal(Int(data, at), Int(data, at + 4))),
                Bodies = ReadAll(file, Table.Bodies, 48, (data, at) => new FileBody(
                    Point(data, at), Point(data, at + 12), Int(data, at + 36), Int(data, at + 40), Int(data, at + 44))),
                Faces = ReadAll(file, Table.Faces, 20, (data, at) => ReadFace(data, at, CornerAt)),
                Finishes = ReadAll(file, Table.Finishes, 76, (data, at) => new FileFinish(
                    Axis(data, at), Axis(data, at + 16), BitConverter.ToUInt32(data, at + 32),
                    GameText.ReadFixed(data, at + 40, NAME_LENGTH), Int(data, at + 72))),
                Light = Copy(file, Table.Light),
                Solids = ReadAll(file, Table.Solids, 12, (data, at) => new FileSolid(
                    Int(data, at), Int(data, at + 4), Int(data, at + 8))),
                Sides = ReadAll(file, Table.Sides, 4, (data, at) => new FileSide(
                    Short(data, at), BitConverter.ToInt16(data, at + 2))),
            };
            MapFileCheck.Check(map);
            return map;
        }

        // Asked for every corner of a map, so the message is only made when it is needed.
        private static void RequireIndex(long index, int count, string what)
        {
            if (index < 0 || index >= count)
            {
                throw new InvalidDataException($"{what} of the map has the index {index}, of {count}.");
            }
        }

        private static FileFace ReadFace(byte[] data, int at, Func<long, Vector3> cornerAt)
        {
            int first = Int(data, at + 4);
            int count = BitConverter.ToInt16(data, at + 8);
            FormatGuard.Require(count >= 3, "A face of the map has less than three corners.");
            var outline = new Vector3[count];
            for (int corner = 0; corner < count; corner++)
            {
                outline[corner] = cornerAt((long)first + corner);
            }

            int end = Array.IndexOf(data, NO_LAMP, at + 12, LAMP_COUNT);
            var lamps = new byte[end < 0 ? LAMP_COUNT : end - at - 12];
            Array.Copy(data, at + 12, lamps, 0, lamps.Length);
            return new FileFace(
                Short(data, at), BitConverter.ToInt16(data, at + 2) != 0, outline,
                BitConverter.ToInt16(data, at + 10), lamps, Math.Max(Int(data, at + 16), NO_LIGHT));
        }

        private static T[] ReadAll<T>(byte[] file, Table table, int size, Func<byte[], int, T> read)
        {
            (int offset, int length) = Find(file, table);
            FormatGuard.Require(length % size == 0, $"The map's table {table} ends in the middle of a record.");
            var records = new T[length / size];
            for (int index = 0; index < records.Length; index++)
            {
                records[index] = read(file, offset + index * size);
            }

            return records;
        }

        private static byte[] Copy(byte[] file, Table table)
        {
            (int offset, int length) = Find(file, table);
            return file.AsSpan(offset, length).ToArray();
        }

        private static (int Offset, int Length) Find(byte[] file, Table table)
        {
            int entry = FIRST_ENTRY + (int)table * ENTRY_SIZE;
            int offset = Int(file, entry);
            int length = Int(file, entry + 4);
            FormatGuard.RequireRange(file.Length, offset, length, $"The map's table {table}");
            return (offset, length);
        }

        private static int Int(byte[] data, int at) => BitConverter.ToInt32(data, at);

        private static ushort Short(byte[] data, int at) => BitConverter.ToUInt16(data, at);

        private static float Single(byte[] data, int at)
        {
            float value = BitConverter.ToSingle(data, at);
            FormatGuard.Require(float.IsFinite(value), "The map has a number that is none.");
            return value;
        }

        private static Vector3 Place(byte[] data, int at)
        {
            Vector3 place = Point(data, at);
            Vector3 size = Vector3.Abs(place);
            FormatGuard.Require(Math.Max(size.X, Math.Max(size.Y, size.Z)) <= FARTHEST, "The map is too large.");
            return place;
        }

        private static Vector3 Point(byte[] data, int at) =>
            new Vector3(Single(data, at), Single(data, at + 4), Single(data, at + 8));

        private static Vector4 Axis(byte[] data, int at) => new Vector4(Point(data, at), Single(data, at + 12));

        private static Vector3 ShortPoint(byte[] data, int at) => new Vector3(
            BitConverter.ToInt16(data, at), BitConverter.ToInt16(data, at + 2), BitConverter.ToInt16(data, at + 4));
    }
}
