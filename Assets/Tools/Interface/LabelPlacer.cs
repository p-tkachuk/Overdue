using System.Collections.Generic;
using UnityEngine;

namespace Overdue.Tools.Interface
{
    /// <summary>
    /// Finds room for the labels of one frame. Ask for the most important first: a label is given a place only
    /// where it is wholly on the screen and covers neither another label nor a blocked area.
    /// </summary>
    public sealed class LabelPlacer
    {
        private readonly List<Rect> taken = new List<Rect>();
        private readonly int maxLabels;
        private readonly float height;
        private readonly float gap;
        private Rect view;
        private int blockedCount;

        /// <param name="height">The height of every label.</param>
        /// <param name="gap">The distance from a marker to its label.</param>
        public LabelPlacer(int maxLabels, float height, float gap)
        {
            this.maxLabels = maxLabels;
            this.height = height;
            this.gap = gap;
        }

        public int Count => taken.Count - blockedCount;

        public bool IsFull => Count >= maxLabels;

        /// <summary>Forgets the labels placed so far.</summary>
        public void Reset(Rect screen)
        {
            view = screen;
            taken.Clear();
            blockedCount = 0;
        }

        /// <summary>Keeps labels off an area. Call it after <see cref="Reset"/> and before placing any.</summary>
        public void Block(Rect area)
        {
            taken.Add(area);
            blockedCount++;
        }

        /// <summary>A place right of the marker, or left of it, for a label of this width.</summary>
        public bool TryPlace(Vector2 marker, float width, out Rect label)
        {
            if (!IsFull)
            {
                label = new Rect(marker.x + gap, marker.y - height * 0.5f, width, height);
                if (TryTake(label))
                {
                    return true;
                }

                label.x = marker.x - gap - width;
                if (TryTake(label))
                {
                    return true;
                }
            }

            label = default;
            return false;
        }

        private bool TryTake(Rect label)
        {
            if (label.xMin < view.xMin || label.xMax > view.xMax || label.yMin < view.yMin || label.yMax > view.yMax)
            {
                return false;
            }

            foreach (Rect other in taken)
            {
                if (other.Overlaps(label))
                {
                    return false;
                }
            }

            taken.Add(label);
            return true;
        }
    }
}
