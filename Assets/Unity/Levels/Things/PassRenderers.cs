using System;
using System.Collections.Generic;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Has Unity draw several passes of a thing in their order. It takes others as the thing is drawn in another way.
    /// </summary>
    internal sealed class PassRenderers : IDisposable
    {
        private readonly SharedNumbers<DrawingNumbers> numbers;
        private readonly Transform parent;

        // There are as many as were ever needed at once; those at the end may have nothing to draw now.
        private readonly List<PassRenderer> renderers = new List<PassRenderer>();
        private IReadOnlyList<Drawing> drawings = Array.Empty<Drawing>();
        private int firstOrder;

        /// <param name="parent">What they have of Unity's goes with it.</param>
        public PassRenderers(SharedNumbers<DrawingNumbers> numbers, Transform parent)
        {
            this.numbers = numbers;
            this.parent = parent;
        }

        /// <summary>How many orders they take up, from the first one on. It never gets less.</summary>
        public int Count => renderers.Count;

        public bool HasAny => drawings.Count > 0;

        public void Take(IReadOnlyList<Drawing> next)
        {
            if (next == drawings)
            {
                return;
            }

            drawings = next;
            for (int index = 0; index < renderers.Count; index++)
            {
                renderers[index].Take(index < next.Count ? next[index] : null);
            }

            for (int index = renderers.Count; index < next.Count; index++)
            {
                var made = new PassRenderer(next[index], numbers, parent);
                made.SetOrder(firstOrder + index);
                renderers.Add(made);
            }
        }

        /// <summary>Has the first one drawn at this place of the order, and the others right after it.</summary>
        public void SetFirstOrder(int order)
        {
            if (order == firstOrder)
            {
                return;
            }

            firstOrder = order;
            for (int index = 0; index < renderers.Count; index++)
            {
                renderers[index].SetOrder(order + index);
            }
        }

        /// <summary>To be asked in each frame in which the thing is seen.</summary>
        public void Show(ThingShape shape, in ThingLook look, in ThingFrame frame)
        {
            for (int index = 0; index < drawings.Count; index++)
            {
                renderers[index].Show(shape, look, frame);
            }
        }

        public void Dispose()
        {
            foreach (PassRenderer renderer in renderers)
            {
                renderer.Dispose();
            }

            renderers.Clear();
        }
    }
}
