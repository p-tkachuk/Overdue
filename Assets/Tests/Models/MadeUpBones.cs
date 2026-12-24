using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;

namespace Overdue.Tests
{
    /// <summary>
    /// Writes a file of a model with bones. As it begins it has one bone at rest, one frame of the sequence "still_a",
    /// three places that follow the bone, and one triangle of them in one surface with the picture "chain.bmp".
    /// </summary>
    internal sealed class MadeUpBones
    {
        private const int HEADER = 144;

        // Stands where nothing is said that counts, and where a table would be that has nothing in it.
        private const int NOTHING = -123456789;

        public int Version { get; set; } = 11;

        /// <summary>Whether the frames are written without the pose of the whole model.</summary>
        public bool SkipsWholePose { get; set; }

        public List<string> Pictures { get; } = new List<string> { "chain.bmp" };

        public List<MadeUpBonePlace> Places { get; } = new List<MadeUpBonePlace>
        {
            new MadeUpBonePlace(0, 0, 0), new MadeUpBonePlace(10, 0, 0), new MadeUpBonePlace(0, 10, 0),
        };

        public List<(int Place, float Across, float Down)[]> Triangles { get; } =
            new List<(int, float, float)[]> { new[] { (0, 0f, 0f), (1, 1f, 0f), (2, 0f, 1f) } };

        /// <summary>Red, green, blue and alpha of each corner; none for a model without.</summary>
        public List<(int Red, int Green, int Blue, int Alpha)> Colors { get; } = new List<(int, int, int, int)>();

        /// <summary>How many triangles each surface has.</summary>
        public List<int> Surfaces { get; } = new List<int> { 1 };

        /// <summary>The bone it hangs on, -1 for none, and what takes a place into its space.</summary>
        public List<(int On, Matrix4x4 Into)> Bones { get; } =
            new List<(int, Matrix4x4)> { (-1, Matrix4x4.Identity) };

        public List<(string Name, int First, int Last)> Sequences { get; } =
            new List<(string, int, int)> { ("still_a", 0, 0) };

        /// <summary>For each frame the pose of the whole model and of each bone.</summary>
        public List<MadeUpPose[]> Frames { get; } =
            new List<MadeUpPose[]> { new[] { new MadeUpPose(), new MadeUpPose() } };

        /// <summary>The shapes of a face: places, and where they go.</summary>
        public List<(int Place, Vector3 To)[]> Shapes { get; } = new List<(int, Vector3)[]>();

        public List<(string Name, int Triangle)> Spots { get; } = new List<(string, int)>();

        /// <summary>Poses behind the frames, which are the last table of the file.</summary>
        public List<MadeUpPose> BehindTheFrames { get; } = new List<MadeUpPose>();

        public byte[] ToFile()
        {
            byte[] Table(Action<BinaryWriter> write) => MadeUpModel.Written(write);
            byte[] names = Table(to => Pictures.ForEach(name => MadeUpModel.WriteName(to, name, 64)));
            byte[] places = Table(to => Places.ForEach(place =>
            {
                Write(to, place.At);
                Write(to, place.Normal);
            }));
            byte[] triangles = Table(to => Triangles.ForEach(
                triangle => triangle.ToList().ForEach(corner => to.Write((ushort)corner.Place))));
            byte[] points = Table(to => Triangles.ForEach(triangle => triangle.ToList().ForEach(corner =>
            {
                to.Write(corner.Across);
                to.Write(corner.Down);
            })));
            byte[] bones = Table(to => Bones.ForEach(bone =>
            {
                to.Write(bone.On + 1);
                to.Write(Enumerable.Repeat((byte)'x', 96).ToArray());
                WriteMatrix(to, bone.Into);
            }));
            byte[] followed = Table(to =>
            {
                to.Write(NOTHING);
                Places.ForEach(place =>
                {
                    to.Write(place.Bones.Length);
                    foreach (int bone in place.Bones)
                    {
                        to.Write(bone);
                        to.Write(1f / place.Bones.Length);
                    }
                });
            });
            byte[] sequences = Table(to => Sequences.ForEach(sequence =>
            {
                MadeUpModel.WriteName(to, sequence.Name, 16);
                to.Write(sequence.First);
                to.Write(sequence.Last);
            }));
            byte[] frames = Table(to =>
            {
                IEnumerable<MadeUpPose> poses = Frames.SelectMany(frame => SkipsWholePose ? frame.Skip(1) : frame);
                foreach (MadeUpPose pose in poses.Concat(BehindTheFrames))
                {
                    Write(to, pose.Move);
                    Write(to, pose.Turns);
                }
            });
            byte[] shapes = Table(WriteShapes);
            byte[] spots = Table(to => Spots.ForEach(spot =>
            {
                MadeUpModel.WriteName(to, spot.Name, 8);
                to.Write(spot.Triangle);
            }));
            byte[] surfaces = Table(to => Surfaces.ForEach(to.Write));
            byte[] colors = Table(to => Colors.ForEach(color => to.Write(
                new[] { (byte)color.Red, (byte)color.Green, (byte)color.Blue, (byte)color.Alpha })));

            byte[][] tables =
            {
                names, places, triangles, points, bones, followed, sequences, shapes, spots, surfaces, colors, frames,
            };
            byte[] header = Table(to => Enumerable.Range(0, HEADER / 4).ToList().ForEach(_ => to.Write(NOTHING)));
            void Set(int at, int number) => BitConverter.GetBytes(number).CopyTo(header, at);
            void Put(int at, byte[] table) => Set(at, table.Length == 0
                ? NOTHING : HEADER + tables.TakeWhile(one => one != table).Sum(one => one.Length));
            Encoding.ASCII.GetBytes("SMDL").CopyTo(header, 0);
            BitConverter.GetBytes((ushort)Version).CopyTo(header, 4);
            foreach ((int at, int count) in new[]
            {
                (20, Pictures.Count), (24, Places.Count), (32, Triangles.Count), (40, Frames.Count),
                (44, Sequences.Count), (48, Bones.Count), (52, Shapes.Count), (56, Spots.Count), (60, Surfaces.Count),
                (72, Colors.Count),
            })
            {
                Set(at, count);
            }

            foreach ((int at, byte[] table) in new[]
            {
                (76, names), (80, places), (88, triangles), (92, points), (96, bones), (100, followed),
                (104, sequences), (108, frames), (116, shapes), (120, spots), (124, surfaces), (136, colors),
            })
            {
                Put(at, table);
            }

            return header.Concat(tables.SelectMany(table => table)).ToArray();
        }

        private void WriteShapes(BinaryWriter to)
        {
            foreach ((int Place, Vector3 To)[] shape in Shapes)
            {
                MadeUpModel.WriteName(to, "smile", 16);
                to.Write(shape.Length);
                to.Write(new byte[12]);
            }

            foreach ((int Place, Vector3 To)[] shape in Shapes)
            {
                shape.ToList().ForEach(move => to.Write(move.Place));
                shape.ToList().ForEach(move => Write(to, move.To));
            }
        }

        // Rows of System.Numerics are what the file has as columns.
        private static void WriteMatrix(BinaryWriter to, Matrix4x4 matrix)
        {
            foreach (float number in new[]
            {
                matrix.M11, matrix.M12, matrix.M13, 0f, matrix.M21, matrix.M22, matrix.M23, 0f,
                matrix.M31, matrix.M32, matrix.M33, 0f, matrix.M41, matrix.M42, matrix.M43, 1f,
            })
            {
                to.Write(number);
            }
        }

        private static void Write(BinaryWriter to, Vector3 three)
        {
            to.Write(three.X);
            to.Write(three.Y);
            to.Write(three.Z);
        }
    }

    /// <summary>A place as the file has it, whose normal is X, and the bones it names.</summary>
    internal sealed class MadeUpBonePlace
    {
        public MadeUpBonePlace(float x, float y, float z, params int[] bones)
        {
            At = new Vector3(x, y, z);
            Bones = bones.Length > 0 ? bones : new[] { 0 };
        }

        public Vector3 At { get; }

        public Vector3 Normal { get; set; } = Vector3.UnitX;

        public int[] Bones { get; set; }
    }

    /// <summary>A pose: a move, and turns about Y, X and Z in degrees.</summary>
    internal sealed class MadeUpPose
    {
        public MadeUpPose(Vector3 move = default, Vector3 turns = default)
        {
            Move = move;
            Turns = turns;
        }

        public Vector3 Move { get; }

        public Vector3 Turns { get; }
    }
}
