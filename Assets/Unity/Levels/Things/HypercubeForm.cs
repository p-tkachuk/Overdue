using System;
using System.Collections.Generic;
using Overdue.Models;
using UnityEngine;
using UnityEngine.Rendering;
using MapVector = System.Numerics.Vector3;
using MapVector2 = System.Numerics.Vector2;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// What all cubes of four dimensions of a level share: 24 faces that add their light to what is there, and right
    /// after each of them its rim of four white lines.
    /// </summary>
    internal sealed class HypercubeForm : IDisposable
    {
        /// <summary>How many corners a face has, which are places of its own.</summary>
        public const int SIDES = 4;

        /// <summary>How many places it takes: the corners of one face after the other.</summary>
        public const int PLACES = FACES * SIDES;

        private const int FACES = 24;
        private const float FACE_ALPHA = 32 / 255f;

        // From the middle to a corner, along each of the four dimensions.
        private const float REACH = 10f;

        // A corner's number has these for the dimensions along which it is on the far side.
        private const int FAR_A = 8;
        private const int FAR_B = 4;
        private const int FAR_C = 2;
        private const int FAR_D = 1;

        // The numbers of the corners round each face. A face hides what comes later, so their order is seen.
        private static readonly int[] CORNERS =
        {
            0, 2, 6, 4, 1, 5, 7, 3, 2, 3, 7, 6, 0, 4, 5, 1, 1, 3, 2, 0, 4, 6, 7, 5,
            8, 10, 14, 12, 9, 13, 15, 11, 10, 11, 15, 14, 8, 12, 13, 9, 9, 11, 10, 8, 12, 14, 15, 13,
            1, 9, 8, 0, 5, 13, 12, 4, 1, 9, 13, 5, 0, 8, 12, 4, 3, 11, 10, 2, 7, 15, 14, 6,
            3, 11, 15, 7, 2, 10, 14, 6, 0, 8, 10, 2, 4, 12, 14, 6, 1, 9, 11, 3, 5, 13, 15, 7,
        };

        private readonly Mesh mesh;

        public HypercubeForm(ModelMaterials materials)
        {
            mesh = ModelMesh.Make("Hypercube", MakeSurface());
            Material material = materials.Make(
                new Pass(null, Blend.Adds, sides: Sides.Both), null, DrawingOrder.THINGS, hasLines: true);
            Drawing = new Drawing(mesh, material, null, LookForm.NO_LIGHT, AlphaFrom.Itself);
        }

        public Drawing Drawing { get; }

        /// <summary>Says where the places of a cube are.</summary>
        /// <param name="places">Room for <see cref="PLACES"/> of them, at the least.</param>
        /// <param name="roll">How far it has turned through itself, in degrees.</param>
        public static void PutPlaces(Span<MapVector> places, float roll)
        {
            float angle = roll * Mathf.Deg2Rad;
            (float sine, float cosine) = (MathF.Sin(angle), MathF.Cos(angle));
            for (int place = 0; place < PLACES; place++)
            {
                places[place] = Turn(CORNERS[place], sine, cosine);
            }
        }

        public void Dispose() => CoreUtils.Destroy(mesh);

        // Turns a corner from its first dimension into each of the others, and leaves the first one out.
        private static MapVector Turn(int corner, float sine, float cosine)
        {
            float a = Along(FAR_A);
            return new MapVector(TurnWithA(Along(FAR_B)), TurnWithA(Along(FAR_C)), TurnWithA(Along(FAR_D)));

            float Along(int far) => (corner & far) != 0 ? REACH : -REACH;

            float TurnWithA(float other)
            {
                float turned = other * cosine - a * sine;
                a = a * cosine + other * sine;
                return turned;
            }
        }

        private static ModelSurface MakeSurface()
        {
            var corners = new List<ModelCorner>();
            var triangles = new List<int>();
            for (int first = 0; first < PLACES; first += SIDES)
            {
                AddTriangles();
                for (int side = 0; side < SIDES; side++)
                {
                    corners.Add(new ModelCorner(first + side, MapVector2.Zero, FACE_ALPHA));
                }

                for (int side = 0; side < SIDES; side++)
                {
                    AddTriangles();
                    AddLine(first + side, first + (side + 1) % SIDES);
                }
            }

            return new ModelSurface(corners, triangles);

            // For the four corners that come next.
            void AddTriangles()
            {
                int next = corners.Count;
                const int LAST = SIDES - 1;
                triangles.AddRange(new[] { next, next + 1, next + 2, next, next + 2, next + LAST });
            }

            void AddLine(int from, int to)
            {
                corners.Add(LineCorner(from, to, -1));
                corners.Add(LineCorner(from, to, 1));
                corners.Add(LineCorner(to, from, 1));
                corners.Add(LineCorner(to, from, -1));
            }
        }

        // White, whatever the light on its place is. The shader takes it to the side of the line.
        private static ModelCorner LineCorner(int place, int otherEnd, int side) =>
            new ModelCorner(place, new MapVector2(otherEnd - place, side), 1f, MapVector.One);
    }
}
