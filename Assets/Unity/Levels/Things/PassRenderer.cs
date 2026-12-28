using System;
using UnityEngine;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Has Unity draw one pass of a thing, and tells the shader how. It can take another one at any time. What it has
    /// of Unity's goes with the parent.
    /// </summary>
    internal sealed class PassRenderer : IDisposable
    {
        // In meters. Who has it knows when it is seen, so Unity is to leave it out nowhere.
        private static readonly Bounds EVERYWHERE = new Bounds(Vector3.zero, Vector3.one * 100000f);

        private readonly SharedNumbers<DrawingNumbers> numbers;
        private readonly int number;
        private readonly MeshRenderer renderer;
        private readonly MeshFilter filter;

        private Drawing drawing;
        private DrawingNumbers written;

        public PassRenderer(Drawing drawing, SharedNumbers<DrawingNumbers> numbers, Transform parent)
        {
            this.numbers = numbers;
            this.drawing = drawing;
            number = numbers.Take(1);
            renderer = UnityObjects.Draw(drawing.Mesh, drawing.Material, EVERYWHERE, parent);
            renderer.SetShaderUserValue((uint)number);
            filter = renderer.GetComponent<MeshFilter>();
        }

        /// <param name="next">Null for nothing.</param>
        public void Take(Drawing next)
        {
            if (next == drawing)
            {
                return;
            }

            if (next == null || drawing == null)
            {
                renderer.enabled = next != null;
            }

            drawing = next;
            if (next != null)
            {
                filter.sharedMesh = next.Mesh;
                renderer.sharedMaterial = next.Material;
            }
        }

        /// <summary>Of several of these in the same queue the one with the highest order comes last.</summary>
        public void SetOrder(int order) => renderer.sortingOrder = order;

        /// <summary>To be asked in each frame in which the thing is seen, if there is something to draw.</summary>
        public void Show(ThingShape shape, in ThingLook look, in ThingFrame frame)
        {
            var now = new DrawingNumbers
            {
                Tint = MapVector.One,
                Alpha = AlphaOf(drawing.Alpha, look),
                Standing = shape.Standing,
                Light = shape.PlaceOfLight(drawing.Light),
            };
            if (drawing.Pass != null && now.Alpha > 0)
            {
                drawing.Pass.Draw(frame.Number, frame.Passed);
                now.Drift = drawing.Pass.DriftWith(look.Drift, frame.Seconds);
            }

            Write(now);
        }

        /// <summary>The same for something of one colour.</summary>
        /// <param name="standing">The index of its <see cref="StandingNumbers"/>.</param>
        /// <param name="light">
        /// Where that begins among all vectors by which the colour is multiplied on each of its places.
        /// </param>
        public void Show(int standing, MapVector color, int light = DrawingNumbers.WHITE) => Write(new DrawingNumbers
        {
            Tint = color, Alpha = 1f, Standing = standing, Light = light,
        });

        public void Dispose() => numbers.GiveBack(number, 1);

        private static float AlphaOf(AlphaFrom from, in ThingLook look) => from switch
        {
            AlphaFrom.Thing => look.Alpha,
            AlphaFrom.Glow => look.Glow,
            _ => 1f,
        };

        private void Write(in DrawingNumbers now)
        {
            // Most stay as they are.
            if (now.Alpha != written.Alpha || now.Drift != written.Drift || now.Light != written.Light
                || now.Tint != written.Tint || now.Standing != written.Standing)
            {
                written = now;
                numbers.Write(number, 1)[0] = now;
            }
        }
    }
}
