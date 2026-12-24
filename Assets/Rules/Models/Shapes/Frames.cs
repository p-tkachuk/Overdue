using System;
using System.Buffers;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>
    /// The frames of a model, which stay packed as its file has them. What is asked for is unpacked each time.
    /// </summary>
    internal abstract class Frames : IFrames
    {
        private readonly byte[] file;
        private readonly int start;
        private readonly int size;
        private readonly bool hasNormals;
        private readonly NormalTable table;
        private readonly TriangleNormals ofTriangles;

        protected Frames(byte[] file, ModelHeader header, NormalTable table, TriangleNormals ofTriangles)
        {
            this.file = file;
            this.table = table;
            this.ofTriangles = ofTriangles;
            start = header.Frames;
            size = header.FrameSize;
            Count = header.FrameCount;
            PlaceCount = header.PlaceCount;
            hasNormals = header.HasNormals && table.Normals != null;
        }

        public int Count { get; }

        public int PlaceCount { get; }

        /// <param name="ofTriangles">Works out the normals that the file does not have.</param>
        public static Frames Of(byte[] file, ModelHeader header, NormalTable table, TriangleNormals ofTriangles) =>
            header.Packing switch
            {
                PackedPlaces.BYTES => new Frames<PlaceOfBytes>(file, header, table, ofTriangles),
                PackedPlaces.BITS => new Frames<PlaceOfBits>(file, header, table, ofTriangles),
                _ => new Frames<PlaceOfShorts>(file, header, table, ofTriangles),
            };

        public Vector3 PlaceAt(int place, Moment moment) => Place(place, Mix(moment));

        public Box BoxOf(int frame)
        {
            int known = FramePair.Known(frame, Count);
            return BoxOf(known, HeadOf(known));
        }

        /// <remarks>
        /// The corner of the frame stays where it would be without the scale, unless the whole model is scaled.
        /// </remarks>
        public Standing Stand(in Stance stance, Moment moment)
        {
            Quaternion turn = Turning.Of(stance.Angles);
            Vector3 move = stance.Place + stance.Offset;
            if (!stance.ScalesWhole)
            {
                Vector3 corner = Mix(moment).Corner;
                move += Vector3.Transform(corner - corner * stance.Scale, turn);
            }

            return new Standing(stance.Scale, turn, move);
        }

        public void Pose(Moment moment, Span<Vector3> places, Span<Vector3> normals)
        {
            FrameMix mix = Mix(moment);
            places = places.Slice(0, PlaceCount);
            if (normals.IsEmpty)
            {
                Unpack(mix, places);
                return;
            }

            normals = normals.Slice(0, PlaceCount);
            if (hasNormals)
            {
                Unpack(mix, places);
                LookUp(mix, mix.IsOneFilled ? table.Normals : table.Upwards,
                    mix.IsOtherFilled ? table.Normals : table.Upwards, normals);
            }
            else if (mix.IsSingle)
            {
                Unpack(mix, places);
                ofTriangles.WorkOut(places, normals);
            }
            else
            {
                WorkOutBoth(mix, places, normals);
            }
        }

        protected ReadOnlySpan<byte> PlacesOf(int frame) =>
            new ReadOnlySpan<byte>(file, start + frame * size + ModelHeader.FRAME_HEAD, size - ModelHeader.FRAME_HEAD);

        protected abstract void Unpack(in FrameMix mix, Span<Vector3> places);

        /// <summary>Mixes the normals whose numbers the frames have.</summary>
        /// <param name="ofOne">The normals of the first frame's numbers.</param>
        protected abstract void LookUp(in FrameMix mix, Vector3[] ofOne, Vector3[] ofOther, Span<Vector3> normals);

        protected abstract Vector3 Place(int place, in FrameMix mix);

        protected abstract Box BoxOf(int frame, in FrameHead head);

        // Each frame has normals of its own, so both have to be there before they are mixed.
        private void WorkOutBoth(in FrameMix mix, Span<Vector3> places, Span<Vector3> normals)
        {
            Unpack(new FrameMix(mix.One, HeadOf(mix.One)), places);
            ofTriangles.WorkOut(places, normals);

            Vector3[] lent = ArrayPool<Vector3>.Shared.Rent(PlaceCount + PlaceCount);
            Span<Vector3> otherPlaces = lent.AsSpan(0, PlaceCount);
            Span<Vector3> otherNormals = lent.AsSpan(PlaceCount, PlaceCount);
            Unpack(new FrameMix(mix.Other, HeadOf(mix.Other)), otherPlaces);
            ofTriangles.WorkOut(otherPlaces, otherNormals);
            for (int place = 0; place < normals.Length; place++)
            {
                Vector3 from = normals[place];
                Vector3 to = otherNormals[place];
                normals[place] = new Vector3(
                    from.X * mix.ShareOfOne + to.X * mix.ShareOfOther,
                    from.Y * mix.ShareOfOne + to.Y * mix.ShareOfOther,
                    from.Z * mix.ShareOfOne + to.Z * mix.ShareOfOther);
            }

            ArrayPool<Vector3>.Shared.Return(lent);

            // In the same way as for one who needs no normals, so that both get the same places to the last bit.
            Unpack(mix, places);
        }

        private FrameMix Mix(Moment moment)
        {
            FramePair pair = FramePair.Of(moment, Count);
            return pair.IsSingle
                ? new FrameMix(pair.One, HeadOf(pair.One))
                : new FrameMix(pair.One, HeadOf(pair.One), pair.Other, HeadOf(pair.Other), pair.ShareOfOther);
        }

        private FrameHead HeadOf(int frame) => FrameHead.Read(file, start + frame * size);
    }
}
