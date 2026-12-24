using System;
using System.Buffers;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>
    /// The frames of a model, which stay packed as its file has them. What is asked for is unpacked each time.
    /// </summary>
    internal abstract class Frames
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

        /// <summary>Where the corner of the frame is, or of what is between two.</summary>
        public Vector3 CornerAt(Moment moment) => Mix(moment).Corner;

        public Vector3 PlaceAt(int place, Moment moment) => Place(place, Mix(moment));

        public Box BoxOf(int frame)
        {
            int known = Known(frame);
            return BoxOf(known, HeadOf(known));
        }

        /// <param name="normals">Empty when nobody needs them.</param>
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
            int one = Known(moment.Frame);
            int other = Known(moment.Next);
            return one == other || moment.Share == 0f
                ? new FrameMix(one, HeadOf(one))
                : new FrameMix(one, HeadOf(one), other, HeadOf(other), moment.Share);
        }

        // One that the model does not have is its first.
        private int Known(int frame) => frame >= 0 && frame < Count ? frame : 0;

        private FrameHead HeadOf(int frame) => FrameHead.Read(file, start + frame * size);
    }
}
