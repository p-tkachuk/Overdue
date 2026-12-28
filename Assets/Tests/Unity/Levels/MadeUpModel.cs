using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>
    /// A model put together from upright panes that look along -X, so that an eye that looks along +X sees their front
    /// when the thing has no angles. The picture lies on each pane once, as that eye sees it. As with the true ones, a
    /// positive roll puts its left side down.
    /// </summary>
    internal sealed class MadeUpModel : IModel
    {
        private const float RADIANS = MathF.PI / 180f;

        // How far a face that is wholly open lifts all places.
        public const float FACE_LIFT = 30f;

        private readonly List<Vector3> places = new List<Vector3>();
        private readonly List<ModelSurface> surfaces = new List<ModelSurface>();
        private readonly List<Skin> skins = new List<Skin>();
        private readonly Vector3[] moves;
        private ModelLook plain;

        /// <param name="moves">How far all places are moved in each of its frames; none for a single frame.</param>
        public MadeUpModel(params Vector3[] moves)
        {
            this.moves = moves.Length == 0 ? new[] { Vector3.Zero } : moves;
        }

        /// <summary>A pane of 40 by 30 that is drawn with one pass.</summary>
        public static MadeUpModel With(Pass pass, bool isSorted = false) =>
            new MadeUpModel().Add(new Skin(new[] { pass }, isSorted));

        /// <summary>A pane that shows a picture as it is.</summary>
        public static MadeUpModel Showing(string picture) => With(new Pass(picture));

        /// <summary>
        /// Two panes in one surface that cross upright, each turned an eighth to its side, in colours of their own.
        /// </summary>
        public static MadeUpModel Crossing(Skin skin, Vector3 first, Vector3 second)
        {
            MadeUpModel model = new MadeUpModel().Add(
                skin, colors: new Vector3?[] { first, first, first, first, second, second, second, second }, times: 2);
            for (int place = 0; place < model.places.Count; place++)
            {
                (float aside, float up) = (model.places[place].Y * MathF.Sqrt(0.5f), model.places[place].Z);
                model.places[place] = new Vector3(place < model.places.Count / 2 ? aside : -aside, aside, up);
            }

            return model;
        }

        public IReadOnlyList<ModelSurface> Surfaces => surfaces;

        public int PlaceCount => places.Count;

        public int FrameCount => moves.Length;

        public IReadOnlyList<Sequence> Sequences { get; } = Array.Empty<Sequence>();

        public IReadOnlyList<string> LookNames => Array.Empty<string>();

        public long Size => 1;

        // ---- What a test sets or looks at

        /// <summary>The way out of it at every place.</summary>
        public Vector3 Normal { get; set; } = -Vector3.UnitX;

        public bool HasFace { get; set; }

        /// <summary>What does not move as the model is scaled, but with <see cref="Stance.ScalesWhole"/>.</summary>
        public Vector3 StaysWhenScaled { get; set; }

        /// <summary>Looks by name, besides the one that <see cref="Add"/> makes.</summary>
        public Dictionary<string, ModelLook> Others { get; } = new Dictionary<string, ModelLook>();

        /// <summary>The name of the look to have when a condition holds, which is written like that name.</summary>
        public string WhenHolds { get; set; }

        public bool IsWithoutLook { get; set; }

        public int LooksAsked { get; private set; }

        public int Poses { get; private set; }

        /// <summary>The look with all skins that were added.</summary>
        public ModelLook Plain => plain ??= new ModelLook(skins);

        // ---- Putting it together

        /// <summary>Adds a surface: a pane, which is drawn with a skin.</summary>
        /// <param name="ahead">How far it is moved along X.</param>
        /// <param name="aside">How far it is moved along Y, which is to the left for that eye.</param>
        /// <param name="alphas">Of its corners: top left, top right, bottom right, bottom left; null for 1.</param>
        /// <param name="colors">
        /// The same for colours that take the place of the light, or those of several panes; null for none.
        /// </param>
        /// <param name="times">How many such panes it has, one like the other.</param>
        public MadeUpModel Add(
            Skin skin, float width = 40f, float height = 30f, float ahead = 0f, float aside = 0f, float[] alphas = null,
            Vector3?[] colors = null, int times = 1)
        {
            float side = width / 2;
            float up = height / 2;
            Vector2[] onPicture = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            var corners = new List<ModelCorner>();
            var triangles = new List<int>();
            for (int pane = 0; pane < times; pane++)
            {
                int first = places.Count;
                int firstCorner = corners.Count;
                places.AddRange(new[]
                {
                    new Vector3(ahead, aside + side, up), new Vector3(ahead, aside - side, up),
                    new Vector3(ahead, aside - side, -up), new Vector3(ahead, aside + side, -up),
                });
                corners.AddRange(onPicture.Select((at, corner) => new ModelCorner(
                    first + corner, at, alphas?[corner] ?? 1f, colors?[(firstCorner + corner) % colors.Length])));
                triangles.AddRange(new[] { 0, 1, 2, 0, 2, 3 }.Select(corner => firstCorner + corner));
            }

            surfaces.Add(new ModelSurface(corners.ToArray(), triangles.ToArray()));
            skins.Add(skin);
            return this;
        }

        // ---- What the model answers

        public ModelLook Look(string name, Func<string, bool> holds)
        {
            LooksAsked++;
            if (IsWithoutLook)
            {
                return null;
            }

            if (name != null)
            {
                return Others.TryGetValue(name, out ModelLook other) ? other : Plain;
            }

            return WhenHolds != null && holds(WhenHolds) ? Others[WhenHolds] : Plain;
        }

        public void Pose(Moment moment, Span<Vector3> into, Span<Vector3> normals)
        {
            Poses++;
            Vector3 move = Vector3.Lerp(moves[Count(moment.Frame)], moves[Count(moment.Next)], moment.Share);
            for (int place = 0; place < places.Count; place++)
            {
                into[place] = places[place] + move;
                if (normals.Length > 0)
                {
                    normals[place] = Normal;
                }
            }
        }

        public void MoveFace(Moment moment, ReadOnlySpan<float> channels, Span<Vector3> into)
        {
            if (!HasFace || channels.Length == 0)
            {
                return;
            }

            for (int place = 0; place < places.Count; place++)
            {
                into[place] += new Vector3(0, 0, channels[0] * FACE_LIFT);
            }
        }

        public Box BoxOf(int frame)
        {
            Vector3 move = moves[Count(frame)];
            return new Box(places.Aggregate(Vector3.Min) + move, places.Aggregate(Vector3.Max) + move);
        }

        public bool TryFindSpot(string name, out int spot)
        {
            spot = 0;
            return false;
        }

        public Spot SpotAt(int spot, Moment moment, in Standing standing) => throw new NotSupportedException();

        public Standing Stand(in Stance stance, Moment moment)
        {
            Quaternion turn = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, stance.Angles.Y * RADIANS)
                * Quaternion.CreateFromAxisAngle(Vector3.UnitY, stance.Angles.X * RADIANS)
                * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -stance.Angles.Z * RADIANS);
            Vector3 stays = stance.ScalesWhole ? Vector3.Zero : (Vector3.One - stance.Scale) * StaysWhenScaled;
            return new Standing(stance.Scale, turn, stance.Place + stance.Offset + Vector3.Transform(stays, turn));
        }

        // A frame that it does not have counts as its first.
        private int Count(int frame) => frame >= 0 && frame < moves.Length ? frame : 0;
    }
}
