using System;
using Overdue.Chance;
using Overdue.Levels;
using UnityEngine;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// A thing of the level that is a cube of four dimensions. It turns through itself as the thing rolls, and its
    /// faces have other colours in each frame.
    /// </summary>
    internal sealed class Hypercube : MadeThing
    {
        private const int PLACES = HypercubeForm.PLACES;

        // Its places are its own, and right after them come the colours on them.
        private const int VECTORS = 2 * PLACES;

        private readonly Dice dice;

        /// <param name="dice">For its colours.</param>
        /// <param name="parent">Where Unity has the level.</param>
        public Hypercube(Entity thing, HypercubeForm form, Dice dice, ThingNumbers numbers, Transform parent)
            : base(thing, form.Drawing, numbers.Vectors.Take(VECTORS), numbers, parent)
        {
            this.dice = dice;
        }

        public override void Dispose()
        {
            base.Dispose();
            Numbers.Vectors.GiveBack(Places, VECTORS);
        }

        protected override void Paint(PassRenderer renderer, int standing, Look look, float roll)
        {
            Span<MapVector> vectors = Numbers.Vectors.Write(Places, VECTORS);
            HypercubeForm.PutPlaces(vectors, roll);
            Span<MapVector> colors = vectors.Slice(PLACES);
            for (int face = 0; face < PLACES; face += HypercubeForm.SIDES)
            {
                var color = new MapVector(dice.Share(), dice.Share(), dice.Share());
                colors.Slice(face, HypercubeForm.SIDES).Fill(color);
            }

            renderer.Show(standing, MapVector.One, Places + PLACES);
        }
    }
}
