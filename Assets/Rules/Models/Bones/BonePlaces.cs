using System;
using System.Buffers.Binary;
using System.IO;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>The places of a model with bones, each in the space of the bone that it follows.</summary>
    internal sealed class BonePlaces
    {
        // In a bone, where the matrix is that takes a place into its space.
        private const int AT_MATRIX = 100;
        private const int COLUMN = 4 * Floats.NUMBER;
        private const int MOVE = 3 * COLUMN;

        // What each place's bones are written with: how many, and for each its number and a float.
        private const int FOLLOWED = 8;

        private readonly Transfer[] intoBones;

        private BonePlaces(Transfer[] intoBones, int count)
        {
            this.intoBones = intoBones;
            Bones = new int[count];
            Places = new Vector3[count];
            Normals = new Vector3[count];
        }

        public int Count => Places.Length;

        /// <summary>The number of the bone that each place follows.</summary>
        public int[] Bones { get; }

        public Vector3[] Places { get; }

        /// <summary>1 long, or nothing for those that have none.</summary>
        public Vector3[] Normals { get; }

        /// <summary>In bytes.</summary>
        public long Size => (long)Count * (Floats.VECTOR + Floats.VECTOR + sizeof(int))
            + (long)intoBones.Length * Transfer.SIZE;

        public static BonePlaces Read(byte[] file, BoneHeader header)
        {
            var places = new BonePlaces(ReadMatrices(file, header), header.PlaceCount);
            places.ReadBones(file, header);
            for (int index = 0; index < places.Count; index++)
            {
                int at = header.Places + index * BoneHeader.PLACE;
                Transfer intoBone = places.intoBones[places.Bones[index]];
                places.Places[index] = intoBone.Place(Floats.Vector(file, at));
                places.Normals[index] = OneLong(intoBone.Way(Floats.Vector(file, at + Floats.VECTOR)));
            }

            return places;
        }

        /// <summary>
        /// Takes a way that a place is moved, as the file has it, into the space of the bone that the place follows.
        /// </summary>
        public Vector3 WayInBone(int place, Vector3 way) => intoBones[Bones[place]].Way(way);

        private static Transfer[] ReadMatrices(byte[] file, BoneHeader header)
        {
            var matrices = new Transfer[header.BoneCount];
            for (int bone = 0; bone < matrices.Length; bone++)
            {
                int at = header.Bones + bone * BoneHeader.BONE + AT_MATRIX;
                matrices[bone] = new Transfer(
                    Floats.Vector(file, at), Floats.Vector(file, at + COLUMN), Floats.Vector(file, at + 2 * COLUMN),
                    Floats.Vector(file, at + MOVE));
            }

            return matrices;
        }

        // Only the first of a place's bones counts.
        private void ReadBones(byte[] file, BoneHeader header)
        {
            long at = (long)header.Followed + sizeof(int);
            for (int index = 0; index < Count; index++)
            {
                long count = NumberAt(file, at);
                at += sizeof(int);
                int bone = NumberAt(file, at);
                if (count < 0 || bone < 0 || bone >= header.BoneCount)
                {
                    throw new InvalidDataException(
                        $"A place follows {count} bones, the first of them {bone} of {header.BoneCount}.");
                }

                Bones[index] = bone;
                // One that has none follows that of the next place's number, which is read once more.
                at += count * FOLLOWED;
            }
        }

        private static int NumberAt(byte[] file, long at)
        {
            if (at < 0 || at > file.Length - sizeof(int))
            {
                throw new InvalidDataException("What places follow goes beyond the file.");
            }

            return BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan((int)at));
        }

        private static Vector3 OneLong(Vector3 normal)
        {
            double length = Math.Sqrt(
                (double)normal.X * normal.X + (double)normal.Y * normal.Y + (double)normal.Z * normal.Z);
            return length > 0
                ? new Vector3((float)(normal.X / length), (float)(normal.Y / length), (float)(normal.Z / length))
                : Vector3.Zero;
        }
    }
}
