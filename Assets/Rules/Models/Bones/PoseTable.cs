using System;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>
    /// What a file says about how the bones are turned and moved in each frame. It stays in the file as it is there.
    /// </summary>
    internal sealed class PoseTable
    {
        /// <summary>The bytes of a pose: a move, and three angles.</summary>
        public const int POSE = Floats.VECTOR + Floats.VECTOR;

        // The file has other axes. What is at (x, y, z) there is at (-z, x, y) for all others.
        private static readonly Transfer OUT_OF_THE_FILE =
            new Transfer(Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitX, Vector3.Zero);

        private readonly byte[] file;
        private readonly int start;
        private readonly int posesInFrame;

        public PoseTable(byte[] file, BoneHeader header)
        {
            this.file = file;
            start = header.Frames;
            posesInFrame = header.BoneCount + 1;
        }

        /// <summary>
        /// Takes a place from the space of the whole model, as the file has it, into that of the contract.
        /// </summary>
        public Transfer OfWhole(int frame) => At(frame, 0).Then(OUT_OF_THE_FILE);

        /// <summary>Takes a place from the space of a bone into that of the bone that it hangs on.</summary>
        public Transfer OfBone(int frame, int bone) => At(frame, bone + 1);

        // Frames can count for more than there are. Behind the file's end nothing is turned or moved.
        private Transfer At(int frame, int index)
        {
            long at = start + ((long)frame * posesInFrame + index) * POSE;
            return at <= file.Length - POSE
                ? Turned(Floats.Vector(file, (int)at + Floats.VECTOR), Floats.Vector(file, (int)at))
                : Transfer.Rest;
        }

        // Turns about Z by the third angle, then about X by the second, then about Y by the first.
        private static Transfer Turned(Vector3 angles, Vector3 move)
        {
            float sinY = MathF.Sin(angles.X * Turning.DEGREE), cosY = MathF.Cos(angles.X * Turning.DEGREE);
            float sinX = MathF.Sin(angles.Y * Turning.DEGREE), cosX = MathF.Cos(angles.Y * Turning.DEGREE);
            float sinZ = MathF.Sin(angles.Z * Turning.DEGREE), cosZ = MathF.Cos(angles.Z * Turning.DEGREE);
            return new Transfer(
                new Vector3(cosY * cosZ + sinY * sinX * sinZ, cosX * sinZ, cosY * sinX * sinZ - sinY * cosZ),
                new Vector3(sinY * sinX * cosZ - cosY * sinZ, cosX * cosZ, sinY * sinZ + cosY * sinX * cosZ),
                new Vector3(sinY * cosX, -sinX, cosY * cosX),
                move);
        }
    }
}
