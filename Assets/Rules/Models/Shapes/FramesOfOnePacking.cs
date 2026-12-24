using System;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Overdue.Models
{
    /// <summary>Unpacks frames whose places are packed in one way.</summary>
    /// <remarks>
    /// This is done for everybody on the screen in every frame. So the loops reckon with single numbers: that is quick
    /// everywhere, and vectors are so only where the runtime knows them.
    /// </remarks>
    internal sealed class Frames<TPlace> : Frames
        where TPlace : struct, IPackedPlace
    {
        public Frames(byte[] file, ModelHeader header, NormalTable table, TriangleNormals ofTriangles)
            : base(file, header, table, ofTriangles)
        {
        }

        protected override void Unpack(in FrameMix mix, Span<Vector3> places)
        {
            float cornerX = mix.Corner.X, cornerY = mix.Corner.Y, cornerZ = mix.Corner.Z;
            float oneX = mix.StepsOfOne.X, oneY = mix.StepsOfOne.Y, oneZ = mix.StepsOfOne.Z;
            ReadOnlySpan<TPlace> one = PackedIn(mix.One);
            if (mix.IsSingle)
            {
                for (int index = 0; index < one.Length; index++)
                {
                    TPlace place = one[index];
                    places[index] = new Vector3(
                        place.X * oneX + cornerX, place.Y * oneY + cornerY, place.Z * oneZ + cornerZ);
                }

                return;
            }

            float otherX = mix.StepsOfOther.X, otherY = mix.StepsOfOther.Y, otherZ = mix.StepsOfOther.Z;
            ReadOnlySpan<TPlace> other = PackedIn(mix.Other);
            for (int index = 0; index < one.Length; index++)
            {
                TPlace from = one[index];
                TPlace to = other[index];
                places[index] = new Vector3(
                    from.X * oneX + to.X * otherX + cornerX,
                    from.Y * oneY + to.Y * otherY + cornerY,
                    from.Z * oneZ + to.Z * otherZ + cornerZ);
            }
        }

        protected override void LookUp(in FrameMix mix, Vector3[] ofOne, Vector3[] ofOther, Span<Vector3> normals)
        {
            ReadOnlySpan<TPlace> one = PackedIn(mix.One);
            if (mix.IsSingle)
            {
                for (int index = 0; index < one.Length; index++)
                {
                    normals[index] = ofOne[one[index].Normal & NormalTable.MASK];
                }

                return;
            }

            float shareOfOne = mix.ShareOfOne;
            float shareOfOther = mix.ShareOfOther;
            ReadOnlySpan<TPlace> other = PackedIn(mix.Other);
            for (int index = 0; index < one.Length; index++)
            {
                Vector3 from = ofOne[one[index].Normal & NormalTable.MASK];
                Vector3 to = ofOther[other[index].Normal & NormalTable.MASK];
                normals[index] = new Vector3(
                    from.X * shareOfOne + to.X * shareOfOther,
                    from.Y * shareOfOne + to.Y * shareOfOther,
                    from.Z * shareOfOne + to.Z * shareOfOther);
            }
        }

        protected override Vector3 Place(int place, in FrameMix mix) =>
            Numbers(PackedIn(mix.One)[place]) * mix.StepsOfOne + Numbers(PackedIn(mix.Other)[place]) * mix.StepsOfOther
            + mix.Corner;

        // Goes by the whole numbers, and turns only the two corners into places.
        protected override Box BoxOf(int frame, in FrameHead head)
        {
            ReadOnlySpan<TPlace> places = PackedIn(frame);
            if (places.Length == 0)
            {
                return default;
            }

            int lowX = int.MaxValue, lowY = int.MaxValue, lowZ = int.MaxValue;
            int highX = 0, highY = 0, highZ = 0;
            for (int index = 0; index < places.Length; index++)
            {
                TPlace place = places[index];
                lowX = Math.Min(lowX, place.X);
                lowY = Math.Min(lowY, place.Y);
                lowZ = Math.Min(lowZ, place.Z);
                highX = Math.Max(highX, place.X);
                highY = Math.Max(highY, place.Y);
                highZ = Math.Max(highZ, place.Z);
            }

            Vector3 low = new Vector3(lowX, lowY, lowZ) * head.Steps + head.Corner;
            Vector3 high = new Vector3(highX, highY, highZ) * head.Steps + head.Corner;

            // Steps can be below 0.
            return new Box(Vector3.Min(low, high), Vector3.Max(low, high));
        }

        private ReadOnlySpan<TPlace> PackedIn(int frame) => MemoryMarshal.Cast<byte, TPlace>(PlacesOf(frame));

        private static Vector3 Numbers(TPlace place) => new Vector3(place.X, place.Y, place.Z);
    }
}
