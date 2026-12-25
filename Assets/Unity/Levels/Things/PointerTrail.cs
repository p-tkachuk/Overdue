using System;
using System.Collections.Generic;
using Overdue.Models;
using Overdue.Showing;
using UnityEngine;
using UnityEngine.Rendering;
using MapTurn = System.Numerics.Quaternion;
using MapVector = System.Numerics.Vector3;
using MapVector2 = System.Numerics.Vector2;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// The trail of the floating pointer: an upright white band through some places, which fades from one to the next.
    /// </summary>
    internal sealed class PointerTrail : IDisposable
    {
        private const int MOST_PLACES = FloatingPointer.LONGEST_TRAIL;

        // The alpha at the first place, and by how much it is less at each that follows.
        private const float FIRST_ALPHA = 0.2f;
        private const float FADING = 0.01f;

        // Each place has two corners: so far above it, and so far below.
        private const int CORNERS = 2 * MOST_PLACES;
        private static readonly MapVector UP = MapVector.UnitZ;

        private readonly ThingNumbers numbers;
        private readonly Mesh mesh;
        private readonly int places;
        private readonly int standing;
        private readonly GameObject place;
        private readonly PassRenderer renderer;
        private bool isShown;

        /// <param name="parent">Where Unity has the level.</param>
        public PointerTrail(ThingNumbers numbers, ModelMaterials materials, Transform parent)
        {
            this.numbers = numbers;
            mesh = ModelMesh.Make("Trail", MakeSurface());
            Material material = materials.Make(
                new Pass(null, Blend.Mixes, writesDepth: false, sides: Sides.Both), null, DrawingOrder.TRAIL);
            places = numbers.Vectors.Take(CORNERS);
            standing = numbers.Standings.Take(1);

            // Its places are those of the map.
            var inMap = new Standing(MapVector.One, MapTurn.Identity, MapVector.Zero);
            numbers.Standings.Write(standing, 1)[0] = new StandingNumbers(inMap, places, places);
            place = UnityObjects.MakePlace("Trail", parent);
            place.SetActive(false);
            var drawing = new Drawing(mesh, material, null, LookForm.NO_LIGHT, AlphaFrom.Itself);
            renderer = new PassRenderer(drawing, numbers.Drawings, place.transform);
            renderer.Show(standing, MapVector.One);
        }

        /// <param name="trail">The places it goes through, in the map; null for none.</param>
        public void Show(List<MapVector> trail)
        {
            bool isSeen = trail != null && trail.Count > 1;
            if (isSeen)
            {
                Span<MapVector> corners = numbers.Vectors.Write(places, CORNERS);
                for (int index = 0; index < MOST_PLACES; index++)
                {
                    // What is left over of the band lies at its end and has no length.
                    MapVector at = trail[Math.Min(index, trail.Count - 1)];
                    corners[2 * index] = at + UP;
                    corners[2 * index + 1] = at - UP;
                }
            }

            if (isSeen != isShown)
            {
                isShown = isSeen;
                place.SetActive(isSeen);
            }
        }

        public void Dispose()
        {
            // While the game runs Unity destroys things only at the end of the frame.
            place.SetActive(false);
            renderer.Dispose();
            numbers.Vectors.GiveBack(places, CORNERS);
            numbers.Standings.GiveBack(standing, 1);
            CoreUtils.Destroy(place);
            CoreUtils.Destroy(mesh);
        }

        private static ModelSurface MakeSurface()
        {
            var corners = new ModelCorner[CORNERS];
            for (int corner = 0; corner < CORNERS; corner++)
            {
                corners[corner] = new ModelCorner(corner, MapVector2.Zero, FIRST_ALPHA - FADING * (corner / 2));
            }

            var triangles = new List<int>();
            for (int above = 0; above < CORNERS - 2; above += 2)
            {
                int below = above + 1;
                triangles.AddRange(new[] { above, above + 2, below + 2, above, below + 2, below });
            }

            return new ModelSurface(corners, triangles);
        }
    }
}
