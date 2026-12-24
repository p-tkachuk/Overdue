using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>A model: a shape, and the looks that it can have.</summary>
    internal sealed class Model : IModel
    {
        private readonly Shape shape;
        private readonly Looks looks;

        public Model(Shape shape, Looks looks)
        {
            this.shape = shape;
            this.looks = looks;
        }

        public IReadOnlyList<ModelSurface> Surfaces => shape.Surfaces;

        public int PlaceCount => shape.Frames.PlaceCount;

        public int FrameCount => shape.Frames.Count;

        public IReadOnlyList<Sequence> Sequences => shape.Sequences;

        public long Size => shape.Size;

        public ModelLook Look(string name, Func<string, bool> holds) => looks.Find(name, holds);

        public void Pose(Moment moment, Span<Vector3> places, Span<Vector3> normals) =>
            shape.Frames.Pose(moment, places, normals);

        public Box BoxOf(int frame) => shape.Frames.BoxOf(frame);

        public bool TryFindSpot(string name, out int spot) => shape.Spots.TryFind(name, out spot);

        public Spot SpotAt(int spot, Moment moment, in Standing standing) => shape.SpotAt(spot, moment, standing);

        public Standing Stand(in Stance stance, Moment moment)
        {
            Quaternion turn = Turning.Of(stance.Angles);
            Vector3 move = stance.Place + stance.Offset;
            if (!stance.ScalesWhole)
            {
                // The corner stays where it would be without the scale.
                Vector3 corner = shape.Frames.CornerAt(moment);
                move += Vector3.Transform(corner - corner * stance.Scale, turn);
            }

            return new Standing(stance.Scale, turn, move);
        }
    }
}
