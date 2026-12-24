using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>Reads the face of a model with bones, whose parts turn as the bones do that they follow.</summary>
    internal sealed class BoneFace : IFaceTurns
    {
        private const int AT_LENGTH = 16;

        private readonly Skeleton skeleton;
        private readonly int[] bones;

        private BoneFace(Skeleton skeleton, int[] bones)
        {
            this.skeleton = skeleton;
            this.bones = bones;
        }

        // As many as there are bones, so that they have the same numbers.
        public int Count => skeleton.Count;

        public long Size => (long)bones.Length * sizeof(int);

        /// <returns>Null when it has none.</returns>
        /// <exception cref="InvalidDataException">The face is damaged.</exception>
        public static Face Read(byte[] file, BoneHeader header, Skeleton skeleton, BonePlaces followers)
        {
            if (header.FaceShapeCount == 0)
            {
                return null;
            }

            var shapes = new FaceMove[header.FaceShapeCount][];
            // What they move comes behind the last of them, for each in turn.
            long at = header.FaceShapes + (long)shapes.Length * BoneHeader.FACE_SHAPE;
            for (int index = 0; index < shapes.Length; index++)
            {
                int length = BinaryPrimitives.ReadInt32LittleEndian(
                    file.AsSpan(header.FaceShapes + index * BoneHeader.FACE_SHAPE + AT_LENGTH));
                long size = (long)length * (sizeof(int) + Floats.VECTOR);
                FormatGuard.RequireRange(file.Length, at, size, "A shape of a face");
                shapes[index] = ReadShape(file, header, (int)at, length, followers);
                at += size;
            }

            // Only these bones are asked for when the face moves.
            int[] bones = skeleton.InOrder(shapes.SelectMany(shape => shape).Select(move => move.Turn).Distinct());
            return new Face(shapes, new BoneFace(skeleton, bones));
        }

        public void At(int frame, Span<Transfer> turns) => skeleton.Stand(frame, bones, turns);

        // The numbers of all its places, and then for each of them where it goes.
        private static FaceMove[] ReadShape(
            byte[] file, BoneHeader header, int start, int length, BonePlaces followers)
        {
            var moves = new FaceMove[length];
            for (int index = 0; index < length; index++)
            {
                int place = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(start + index * sizeof(int)));
                if (place < 0 || place >= header.PlaceCount)
                {
                    throw new InvalidDataException($"A face moves the place {place} of {header.PlaceCount}.");
                }

                Vector3 from = Floats.Vector(file, header.Places + place * BoneHeader.PLACE);
                Vector3 to = Floats.Vector(file, start + length * sizeof(int) + index * Floats.VECTOR);
                moves[index] = new FaceMove(place, followers.Bones[place], followers.WayInBone(place, to - from));
            }

            return moves;
        }
    }
}
