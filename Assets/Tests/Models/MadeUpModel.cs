using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;

namespace Overdue.Tests
{
    /// <summary>
    /// Writes a model file. As it begins it has one frame, and no places, triangles, surfaces or spots.
    /// </summary>
    internal sealed class MadeUpModel
    {
        private const int HEADER = 96;
        private const int PICTURE_NAME = 64;

        // Stands where nothing is said that counts.
        private const int NOTHING = -12345;

        public int Version { get; set; } = 15;

        /// <summary>How places are packed: 0, 1 or 2.</summary>
        public int Packing { get; set; }

        /// <summary>What the header says of the size of a frame beyond what it is.</summary>
        public int WrongSize { get; set; }

        public List<MadeUpFrame> Frames { get; } = new List<MadeUpFrame>();

        /// <summary>Those of the table of triangles: three numbers of places each.</summary>
        public List<int[]> Triangles { get; } = new List<int[]>();

        public List<MadeUpSurface> Surfaces { get; } = new List<MadeUpSurface>();

        public List<(string Name, int Triangle)> Spots { get; } = new List<(string, int)>();

        /// <summary>A model with one triangle, in one surface, whose picture is "coat.bmp".</summary>
        public static MadeUpModel Triangle(params MadeUpFrame[] frames)
        {
            var model = new MadeUpModel();
            model.Frames.AddRange(frames.Length > 0
                ? frames : new[] { new MadeUpFrame("still_a_01", (0, 0, 0), (10, 0, 0), (0, 10, 0)) });
            model.Triangles.Add(new[] { 0, 1, 2 });
            model.Surfaces.Add(new MadeUpSurface("coat.bmp").Strip((0, 0, 0), (1, 1, 0), (2, 0, 1)));
            return model;
        }

        public byte[] ToFile()
        {
            int places = Frames[0].Places.Count;
            byte[] frames = Written(to => Frames.ForEach(frame => frame.Write(to, Packing)));
            byte[] names = Written(to => Surfaces.ForEach(one => WriteName(to, one.Picture, PICTURE_NAME)));
            byte[] triangles = Written(to =>
            {
                foreach (int[] triangle in Triangles)
                {
                    foreach (int place in triangle)
                    {
                        to.Write((ushort)place);
                    }

                    to.Write(new byte[6]);
                }
            });
            byte[] strips = Written(to =>
            {
                Surfaces.ForEach(one => one.Write(to));
                // The files have a zero behind the last one.
                to.Write(0);
            });
            byte[] lengths = Written(to => Surfaces.ForEach(one => to.Write((ushort)one.Strips.Count)));
            byte[] spots = Written(to => Spots.ForEach(spot =>
            {
                WriteName(to, spot.Name, 8);
                to.Write(spot.Triangle);
            }));
            byte[] points = new byte[4];

            // In no order that the header would suggest.
            byte[][] tables = { spots, frames, points, lengths, names, triangles, strips };
            int At(byte[] table) => HEADER + tables.TakeWhile(one => one != table).Sum(one => one.Length);
            return Written(to =>
            {
                to.Write(Encoding.ASCII.GetBytes("IDP2"));
                to.Write((ushort)Version);
                to.Write((ushort)Packing);
                foreach (int number in new[]
                {
                    NOTHING, NOTHING, frames.Length / Frames.Count + WrongSize, Surfaces.Count, places, 1,
                    Triangles.Count, strips.Length / 4, Frames.Count, At(names), At(points), At(triangles), At(frames),
                    At(strips), At(strips) + strips.Length - 1, Surfaces.Count, At(lengths),
                })
                {
                    to.Write(number);
                }

                to.Write(NOTHING);
                to.Write(NOTHING);
                to.Write(NOTHING);
                to.Write(Spots.Count);
                to.Write(At(spots));
                foreach (byte[] table in tables)
                {
                    to.Write(table);
                }
            });
        }

        /// <summary>Writes a name into a field, and something other than zeros behind its end.</summary>
        internal static void WriteName(BinaryWriter to, string name, int length)
        {
            var field = Enumerable.Repeat((byte)'x', length).ToArray();
            Encoding.ASCII.GetBytes(name).CopyTo(field, 0);
            if (name.Length < length)
            {
                field[name.Length] = 0;
            }

            to.Write(field);
        }

        internal static byte[] Written(Action<BinaryWriter> write)
        {
            var file = new MemoryStream();
            write(new BinaryWriter(file));
            return file.ToArray();
        }
    }

    /// <summary>A frame whose steps are 1 and whose corner is 0, unless something else is set.</summary>
    internal sealed class MadeUpFrame
    {
        public MadeUpFrame(string name, params (int X, int Y, int Z)[] places)
        {
            Name = name;
            Places = places.ToList();
            Normals = new int[places.Length];
        }

        public string Name { get; }

        public Vector3 Steps { get; set; } = Vector3.One;

        public Vector3 Corner { get; set; }

        public List<(int X, int Y, int Z)> Places { get; }

        /// <summary>The number of each place's normal.</summary>
        public int[] Normals { get; set; }

        public void Write(BinaryWriter to, int packing)
        {
            foreach (Vector3 three in new[] { Steps, Corner })
            {
                to.Write(three.X);
                to.Write(three.Y);
                to.Write(three.Z);
            }

            MadeUpModel.WriteName(to, Name, 16);
            for (int index = 0; index < Places.Count; index++)
            {
                (int x, int y, int z) = Places[index];
                switch (packing)
                {
                    case 0:
                        to.Write((byte)x);
                        to.Write((byte)y);
                        to.Write((byte)z);
                        break;
                    case 1:
                        to.Write((uint)x | ((uint)y << 11) | ((uint)z << 21));
                        break;
                    default:
                        to.Write((ushort)x);
                        to.Write((ushort)y);
                        to.Write((ushort)z);
                        break;
                }

                to.Write((ushort)Normals[index]);
            }
        }
    }

    internal sealed class MadeUpSurface
    {
        public MadeUpSurface(string picture) => Picture = picture;

        public string Picture { get; }

        public List<(int Count, (int Place, float Across, float Down)[] Corners)> Strips { get; } =
            new List<(int, (int, float, float)[])>();

        public MadeUpSurface Strip(params (int Place, float Across, float Down)[] corners)
        {
            Strips.Add((corners.Length, corners));
            return this;
        }

        /// <summary>One whose number is negative.</summary>
        public MadeUpSurface Fan(params (int Place, float Across, float Down)[] corners)
        {
            Strips.Add((-corners.Length, corners));
            return this;
        }

        public void Write(BinaryWriter to)
        {
            foreach ((int count, (int Place, float Across, float Down)[] corners) in Strips)
            {
                to.Write(count);
                foreach ((int place, float across, float down) in corners)
                {
                    to.Write(across);
                    to.Write(down);
                    to.Write(place);
                }
            }
        }
    }
}
