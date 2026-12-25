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
    /// What all squares of a level share: a pane that stands upright and faces along X. It fades out towards its rim.
    /// </summary>
    internal sealed class SquareForm : IDisposable
    {
        // From the middle to the rim, and to where it begins to fade.
        private const float REACH = 10f;
        private const float FULL_REACH = 8f;

        private const int SIDES = 4;

        private readonly ThingNumbers numbers;
        private readonly Mesh mesh;

        public SquareForm(ThingNumbers numbers, ModelMaterials materials)
        {
            this.numbers = numbers;
            mesh = ModelMesh.Make("Square", MakeSurface());
            Material material = materials.Make(
                new Pass(null, Blend.Mixes, AlphaTest.AboveZero), null, DrawingOrder.THINGS);
            Drawing = new Drawing(mesh, material, null, LookForm.NO_LIGHT, AlphaFrom.Itself);
            Places = numbers.Vectors.Take(2 * SIDES);
            Span<MapVector> places = numbers.Vectors.Write(Places, 2 * SIDES);
            PutCorners(places, REACH);
            PutCorners(places.Slice(SIDES), FULL_REACH);
        }

        public Drawing Drawing { get; }

        /// <summary>Where its places begin among all vectors.</summary>
        public int Places { get; }

        public void Dispose()
        {
            numbers.Vectors.GiveBack(Places, 2 * SIDES);
            CoreUtils.Destroy(mesh);
        }

        // Clockwise for one who sees its front, who has Y on the right.
        private static void PutCorners(Span<MapVector> places, float reach)
        {
            places[0] = new MapVector(0, -reach, reach);
            places[1] = new MapVector(0, reach, reach);
            places[2] = new MapVector(0, reach, -reach);
            places[SIDES - 1] = new MapVector(0, -reach, -reach);
        }

        // The outer corners come first and then the inner ones, which have all of its colour.
        private static ModelSurface MakeSurface()
        {
            var corners = new ModelCorner[2 * SIDES];
            for (int corner = 0; corner < SIDES; corner++)
            {
                corners[corner] = new ModelCorner(corner, MapVector2.Zero, 0f);
                corners[SIDES + corner] = new ModelCorner(SIDES + corner, MapVector2.Zero);
            }

            const int LAST = 2 * SIDES - 1;
            var triangles = new List<int>
            {
                SIDES, SIDES + 1, SIDES + 2, SIDES, SIDES + 2, LAST,
            };
            for (int side = 0; side < SIDES; side++)
            {
                int next = (side + 1) % SIDES;
                triangles.AddRange(new[] { side, next, SIDES + next, side, SIDES + next, SIDES + side });
            }

            return new ModelSurface(corners, triangles);
        }
    }
}
