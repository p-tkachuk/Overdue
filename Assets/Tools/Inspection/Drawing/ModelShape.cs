using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Unity.Space;

namespace Overdue.Tools.Inspection
{
    /// <summary>The model of an entity, as it stands and moves now.</summary>
    internal sealed class ModelShape : ItemShape
    {
        private const int CORNERS = 8;

        private readonly IModel model;
        private readonly Vector3[] box = new Vector3[CORNERS];

        // As they are in the model's own space.
        private readonly Vector3[] places;
        private readonly Vector3[] normals;

        private Stance stance;
        private Moment moment;
        private float faceBefore;
        private Standing standing;
        private IReadOnlyList<(Vector3 Start, Vector3 End)> edges;

        private ModelShape(SceneItem item, IModel model)
            : base(item)
        {
            this.model = model;
            places = new Vector3[model.PlaceCount];
            normals = new Vector3[model.PlaceCount];
            Look look = item.Entity.Look;
            moment = look.Moment;
            if (!item.IsThere)
            {
                // Nothing plays what one does who is not there.
                foreach (Sequence sequence in model.Sequences)
                {
                    if (sequence.Name == item.Entity.Animation.Own)
                    {
                        moment = new Moment(sequence.First);
                    }
                }
            }

            stance = StanceOf(item.Entity, 1f);
            Stand();
        }

        public override IReadOnlyList<(Vector3 Start, Vector3 End)> Edges => edges ??= InspectionShapes.BoxEdges(box);

        /// <returns>Null for one that has no model which can be read.</returns>
        public static ModelShape Of(SceneItem item, IModels names, IKept<IModel> models)
        {
            Look look = item.Entity.Look;
            if (string.IsNullOrEmpty(look.Model) || look.Model == Look.SQUARE)
            {
                return null;
            }

            IModel model = models.Get(names.Name(look.Model).Path);
            return model == null ? null : new ModelShape(item, model);
        }

        public override bool Follow(float share)
        {
            Entity entity = Item.Entity;
            if (!Item.IsThere)
            {
                return false;
            }

            Look look = entity.Look;
            Stance now = StanceOf(entity, share);
            float face = 0f;
            foreach (float open in look.Face)
            {
                face = face * 2f + open;
            }

            if (IsSame(now, stance) && IsSame(look.Moment, moment) && face == faceBefore)
            {
                return false;
            }

            stance = now;
            moment = look.Moment;
            faceBefore = face;
            Stand();
            return true;
        }

        public override void AddTriangles(TriangleList into)
        {
            Pose();
            int first = into.Corners.Count;
            AddPlaces(into);
            foreach (ModelSurface surface in model.Surfaces)
            {
                foreach (int corner in surface.Triangles)
                {
                    into.Triangles.Add(first + surface.Corners[corner].Place);
                }
            }
        }

        // Many models are done in each frame, so each place is done once, by the model's axes as they lie in Unity.
        private void AddPlaces(TriangleList into)
        {
            Vector3 scale = standing.Scale;
            UnityEngine.Vector3 middle = MapSpace.ToUnityPosition(standing.InMap(Vector3.Zero));
            UnityEngine.Vector3 ahead = MapSpace.ToUnityPosition(Turned(Vector3.UnitX * scale.X));
            UnityEngine.Vector3 aside = MapSpace.ToUnityPosition(Turned(Vector3.UnitY * scale.Y));
            UnityEngine.Vector3 up = MapSpace.ToUnityPosition(Turned(Vector3.UnitZ * scale.Z));

            // Normals go against the scale. Something flat has a 0 in it, and no rim.
            Vector3 back = scale.X * scale.Y * scale.Z == 0f ? Vector3.Zero : Vector3.One / scale;
            UnityEngine.Vector3 aheadOut = MapSpace.ToUnityDirection(Turned(Vector3.UnitX * back.X));
            UnityEngine.Vector3 asideOut = MapSpace.ToUnityDirection(Turned(Vector3.UnitY * back.Y));
            UnityEngine.Vector3 upOut = MapSpace.ToUnityDirection(Turned(Vector3.UnitZ * back.Z));
            for (int index = 0; index < places.Length; index++)
            {
                Vector3 place = places[index];
                Vector3 normal = normals[index];
                into.Corners.Add(middle + ahead * place.X + aside * place.Y + up * place.Z);
                into.Normals.Add((aheadOut * normal.X + asideOut * normal.Y + upOut * normal.Z).normalized);
            }
        }

        private Vector3 Turned(Vector3 way) => Vector3.Transform(way, standing.Turn);

        private static Stance StanceOf(Entity entity, float share) => new Stance(
            OnItsWay.PlaceOf(entity, share), OnItsWay.AnglesOf(entity, share), OnItsWay.ScaleOf(entity, share),
            entity.Look.Offset, entity.Look.ScalesWhole);

        private static bool IsSame(in Stance one, in Stance other) => one.Place == other.Place
            && one.Angles == other.Angles && one.Scale == other.Scale && one.Offset == other.Offset
            && one.ScalesWhole == other.ScalesWhole;

        private static bool IsSame(in Moment one, in Moment other) =>
            one.Frame == other.Frame && one.Next == other.Next && one.Share == other.Share;

        private void Stand()
        {
            edges = null;
            standing = model.Stand(stance, moment);
            Box one = model.BoxOf(moment.Frame);
            Box other = model.BoxOf(moment.Next);
            Vector3 low = Vector3.Min(one.Lowest, other.Lowest);
            Vector3 high = Vector3.Max(one.Highest, other.Highest);
            var lowest = new Vector3(float.PositiveInfinity);
            var highest = new Vector3(float.NegativeInfinity);
            for (int corner = 0; corner < CORNERS; corner++)
            {
                // In the order of InspectionShapes.BoxCorners.
                box[corner] = standing.InMap(new Vector3(
                    (corner & 1) == 0 ? low.X : high.X, (corner & 2) == 0 ? low.Y : high.Y,
                    (corner & 4) == 0 ? low.Z : high.Z));
                lowest = Vector3.Min(lowest, box[corner]);
                highest = Vector3.Max(highest, box[corner]);
            }

            Aim(PickTarget.Solid(lowest, highest, FindTriangles));
        }

        private Vector3[] FindTriangles()
        {
            Pose();
            var corners = new List<Vector3>();
            foreach (ModelSurface surface in model.Surfaces)
            {
                foreach (int corner in surface.Triangles)
                {
                    corners.Add(standing.InMap(places[surface.Corners[corner].Place]));
                }
            }

            return corners.ToArray();
        }

        private void Pose()
        {
            model.Pose(moment, places, normals);
            if (Item.IsThere && model.HasFace)
            {
                model.MoveFace(moment, Item.Entity.Look.Face, places);
            }
        }
    }
}
