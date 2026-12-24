using System;
using System.Buffers.Binary;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>Reads floats out of files and tables.</summary>
    internal static class Floats
    {
        /// <summary>The bytes of a float.</summary>
        public const int NUMBER = sizeof(float);

        /// <summary>The bytes of three floats: X, Y and Z.</summary>
        public const int VECTOR = NUMBER + NUMBER + NUMBER;

        public static float Number(byte[] data, int at) =>
            BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(at)));

        public static Vector3 Vector(byte[] data, int at) => new Vector3(
            Number(data, at), Number(data, at + NUMBER), Number(data, at + NUMBER + NUMBER));
    }
}
