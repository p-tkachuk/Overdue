using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;

namespace Overdue.Tests
{
    /// <summary>Writes the blocks at the end of a text that make a face.</summary>
    internal sealed class MadeUpFace
    {
        private const string LETTERS = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz./";
        private const int ROOM = 24;
        private const int LINE = 57;

        public string Bone { get; set; } = "HEAD";

        /// <summary>A matrix for each frame, whose rows are those of the file.</summary>
        public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();

        public List<(int Place, Vector3 By)[]> Shapes { get; } = new List<(int, Vector3)[]>();

        /// <summary>
        /// One with a matrix at rest, and as many shapes: the shape n moves the place 0 by n + 1 along X.
        /// </summary>
        public static MadeUpFace OfShapes(int count)
        {
            var face = new MadeUpFace();
            face.Matrices.Add(Matrix4x4.Identity);
            for (int shape = 0; shape < count; shape++)
            {
                face.Shapes.Add(new[] { (0, new Vector3(shape + 1, 0, 0)) });
            }

            return face;
        }

        /// <summary>A text with one look and these blocks.</summary>
        public override string ToString() => LOOK + Block("ANIP", new byte[30]) + BoneBlock() + ShapesBlock();

        public const string LOOK = "profile\n{\nskin\n{\npass\n{\nmap a\n}\n}\n}\n";

        public string BoneBlock() => Block("BONE", MadeUpModel.Written(to =>
        {
            to.Write(new byte[20]);
            to.Write(Encoding.ASCII.GetBytes(Bone));
            foreach (Matrix4x4 matrix in Matrices)
            {
                foreach (float number in new[]
                {
                    matrix.M11, matrix.M12, matrix.M13, matrix.M14, matrix.M21, matrix.M22, matrix.M23, matrix.M24,
                    matrix.M31, matrix.M32, matrix.M33, matrix.M34, matrix.M41, matrix.M42, matrix.M43, matrix.M44,
                })
                {
                    to.Write(number);
                }
            }
        }));

        public string ShapesBlock() => Block("MRPH", MadeUpModel.Written(to =>
        {
            to.Write(new byte[8]);
            to.Write(Encoding.ASCII.GetBytes(Bone));
            to.Write(Shapes.Count);
            int at = 16 + Shapes.Count * 12;
            foreach ((int Place, Vector3 By)[] shape in Shapes)
            {
                to.Write(Encoding.ASCII.GetBytes("grin"));
                to.Write(at);
                to.Write(shape.Length);
                at += shape.Length * 16;
            }

            foreach ((int place, Vector3 by) in Shapes.SelectMany(shape => shape))
            {
                to.Write(place);
                to.Write(by.X);
                to.Write(by.Y);
                to.Write(by.Z);
            }
        }));

        public static string Block(string name, byte[] bytes)
        {
            var room = Enumerable.Repeat((byte)255, (bytes.Length + ROOM - 1) / ROOM * ROOM).ToArray();
            bytes.CopyTo(room, 0);
            // The last number says nothing.
            var text = new StringBuilder($"${name}:{bytes.Length:X8}:{room.Length:X8}:0BADF00D\n");
            for (int from = 0; from < room.Length; from += LINE)
            {
                text.Append('&');
                for (int at = from; at < Math.Min(from + LINE, room.Length); at += 3)
                {
                    int three = (room[at] << 16) | (room[at + 1] << 8) | room[at + 2];
                    text.Append(LETTERS[three >> 18]).Append(LETTERS[(three >> 12) & 63])
                        .Append(LETTERS[(three >> 6) & 63]).Append(LETTERS[three & 63]);
                }

                text.Append('\n');
            }

            return text.ToString();
        }
    }
}
