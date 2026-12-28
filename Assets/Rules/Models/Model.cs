using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>A model: a shape, the looks that it can have, and perhaps a face.</summary>
    internal sealed class Model : IModel
    {
        private readonly Shape shape;
        private readonly Looks looks;
        private readonly Face face;

        /// <param name="face">Null for a model without one.</param>
        public Model(Shape shape, Looks looks, Face face = null)
        {
            this.shape = shape;
            this.looks = looks;
            this.face = face;
            Size = shape.Size + (face?.Size ?? 0);
        }

        public IReadOnlyList<ModelSurface> Surfaces => shape.Surfaces;

        public int PlaceCount => shape.Frames.PlaceCount;

        public int FrameCount => shape.Frames.Count;

        public IReadOnlyList<Sequence> Sequences => shape.Sequences;

        public long Size { get; }

        public bool HasFace => face != null;

        public ModelLook Look(string name, Func<string, bool> holds) => looks.Find(name, holds);

        public IReadOnlyList<string> LookNames => looks.Names;

        public void Pose(Moment moment, Span<Vector3> places, Span<Vector3> normals) =>
            shape.Frames.Pose(moment, places, normals);

        public void MoveFace(Moment moment, ReadOnlySpan<float> channels, Span<Vector3> places) =>
            face?.Move(FramePair.Of(moment, FrameCount), channels, places);

        public Box BoxOf(int frame) => shape.Frames.BoxOf(frame);

        public bool TryFindSpot(string name, out int spot) => shape.Spots.TryFind(name, out spot);

        public Spot SpotAt(int spot, Moment moment, in Standing standing) => shape.SpotAt(spot, moment, standing);

        public Standing Stand(in Stance stance, Moment moment) => shape.Frames.Stand(stance, moment);
    }
}
