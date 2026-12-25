using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// A map put together face by face, with light and sight as a test wants them. All of it can be seen, if nothing
    /// else is said.
    /// </summary>
    internal sealed class MadeUpDrawnMap : IMap, ILightmaps, ISight
    {
        private readonly List<Face> faces = new List<Face>();
        private readonly List<Body> bodies =
            new List<Body> { new Body(new Vector3(-4000), new Vector3(4000), Array.Empty<Solid>()) };
        private readonly Dictionary<int, Func<int, int, byte[]>> light = new Dictionary<int, Func<int, int, byte[]>>();
        private readonly HashSet<int> changed = new HashSet<int>();

        public string Name => "madeup";

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things { get; } =
            new[] { new Dictionary<string, string>() };

        public string ThingsText => string.Empty;

        public IReadOnlyList<Body> Bodies => bodies;

        public IReadOnlyList<Face> Faces => faces;

        public IReadOnlyList<FogBody> Fogs { get; set; } = new FogBody[0];

        // ---- What a test looks at or sets

        /// <summary>The faces of the world that cannot be seen.</summary>
        public HashSet<int> Unseen { get; } = new HashSet<int>();

        /// <summary>Whether something in a box can be seen.</summary>
        public Func<Vector3, Vector3, bool> SeesBox { get; set; } = (lowest, highest) => true;

        public List<(Vector3 Lowest, Vector3 Highest)> AskedBoxes { get; } = new List<(Vector3, Vector3)>();

        public Vector3 LookedFrom { get; private set; }

        public ISet<int> LookedThrough { get; private set; }

        public List<SkyPiece> SkyPieces { get; } = new List<SkyPiece>();

        public Plane[] SkySides { get; private set; } = new Plane[0];

        public Lights LitBy { get; private set; }

        public int Paints { get; private set; }

        /// <summary>The light on what stands at a place, and how often it was asked for.</summary>
        public Func<Vector3, Vector3> LightOn { get; set; } = place => Vector3.One;

        public int LightsAsked { get; private set; }

        /// <summary>
        /// Faces whose light changes at every asking, all of them at once. That takes no new memory, so that a test can
        /// count what the view leaves.
        /// </summary>
        public Face[] Flickering { get; set; } = new Face[0];

        /// <summary>
        /// Adds a face whose picture lies on it with a pixel for a unit, from its first corner on: it goes to the right
        /// along the first side and down along the last one.
        /// </summary>
        /// <param name="corners">Clockwise as seen from the front, the top left one first.</param>
        /// <param name="lightAt">Red, green and blue of a sample; null for a face without a lightmap.</param>
        /// <param name="samples">How many samples it has across and down.</param>
        /// <param name="shift">How many pixels of the picture lie to the left of the first corner.</param>
        /// <param name="middle">What the map says its middle is; null for that of its corners.</param>
        /// <param name="beyond">How far its rim lies outside of the middles of its outer samples, in samples.</param>
        public Face Add(
            Surface surface, Vector3[] corners, Func<int, int, byte[]> lightAt = null, (int, int) samples = default,
            int body = 0, float shift = 0f, float beyond = 0f, Vector3? middle = null)
        {
            Vector3 right = Vector3.Normalize(corners[1] - corners[0]);
            Vector3 down = Vector3.Normalize(corners[corners.Length - 1] - corners[0]);
            float width = Vector3.Distance(corners[0], corners[1]);
            float height = Vector3.Distance(corners[0], corners[corners.Length - 1]);
            (int lightWidth, int lightHeight) = samples;
            Corner[] made = corners.Select(place =>
            {
                Vector3 way = place - corners[0];
                var onPicture = new Vector2(Vector3.Dot(way, right), Vector3.Dot(way, down));

                // From the middle of the first sample to that of the last one, if nothing else is said.
                var onLight = new Vector2(
                    0.5f - beyond + onPicture.X / width * (lightWidth - 1 + 2 * beyond),
                    0.5f - beyond + onPicture.Y / height * (lightHeight - 1 + 2 * beyond));
                return new Corner(
                    place, onPicture + new Vector2(shift, 0), lightAt == null ? Vector2.Zero : onLight);
            }).ToArray();
            int[] triangles = Enumerable.Range(1, corners.Length - 2)
                .SelectMany(corner => new[] { 0, corner, corner + 1 }).ToArray();
            var face = new Face(
                faces.Count, body, surface, made, triangles,
                middle ?? corners.Aggregate(Vector3.Add) / corners.Length, lightWidth, lightHeight);
            faces.Add(face);
            if (lightAt != null)
            {
                light.Add(face.Number, lightAt);
                changed.Add(face.Number);
            }

            return face;
        }

        /// <summary>Adds a face that has corners and a lightmap but no triangles, as many maps have some.</summary>
        public void AddWithoutTriangles(Surface surface, Vector3[] corners)
        {
            var face = new Face(
                faces.Count, 0, surface,
                corners.Select(place => new Corner(place, Vector2.Zero, new Vector2(0.5f, 0.5f))).ToArray(), new int[0],
                corners.Aggregate(Vector3.Add) / corners.Length, 2, 2);
            faces.Add(face);
            ChangeLight(face, (across, down) => new byte[] { 255, 255, 255 });
        }

        /// <summary>Adds a body, whose faces come after it.</summary>
        public int AddBody(Vector3 lowest, Vector3 highest)
        {
            bodies.Add(new Body(lowest, highest, Array.Empty<Solid>()));
            return bodies.Count - 1;
        }

        public void ChangeLight(Face face, Func<int, int, byte[]> lightAt)
        {
            light[face.Number] = lightAt;
            changed.Add(face.Number);
        }

        // ---- What the map answers

        public ILightmaps Light() => this;

        public ISight Sight() => this;

        public Vector3 LightAt(Vector3 place, Lights lights)
        {
            LightsAsked++;
            return LightOn(place);
        }

        IReadOnlyList<Face> ILightmaps.Update(Lights lights)
        {
            LitBy = lights;
            if (changed.Count == 0)
            {
                return Flickering;
            }

            Face[] now = changed.Select(number => faces[number]).ToArray();
            changed.Clear();
            return now;
        }

        void ILightmaps.Paint(Face face, Span<byte> samples)
        {
            Paints++;
            if (samples.Length != face.LightWidth * face.LightHeight * 3)
            {
                throw new ArgumentException("This is no room for the samples of the face.");
            }

            if (Array.IndexOf(Flickering, face) >= 0)
            {
                samples.Fill((byte)Paints);
                return;
            }

            for (int at = 0; at < samples.Length; at++)
            {
                int sample = at / 3;
                samples[at] = light[face.Number](sample % face.LightWidth, sample / face.LightWidth)[at % 3];
            }
        }

        bool ISight.LookFrom(Vector3 eye, ISet<int> open)
        {
            LookedFrom = eye;
            LookedThrough = open;
            return true;
        }

        bool ISight.CanSee(Face face) => !Unseen.Contains(face.Number);

        bool ISight.CanSee(Vector3 lowest, Vector3 highest)
        {
            AskedBoxes.Add((lowest, highest));
            return SeesBox(lowest, highest);
        }

        IReadOnlyList<SkyPiece> ISight.SkyWithin(IReadOnlyList<Plane> sides, Sky sky)
        {
            if (SkySides.Length != sides.Count)
            {
                SkySides = new Plane[sides.Count];
            }

            for (int side = 0; side < sides.Count; side++)
            {
                SkySides[side] = sides[side];
            }

            return SkyPieces;
        }
    }
}
