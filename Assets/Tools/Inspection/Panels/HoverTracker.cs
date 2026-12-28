using UnityEngine;

namespace Overdue.Tools.Inspection
{
    /// <summary>What the pointer and the mouse buttons are doing in one frame.</summary>
    internal readonly struct PointerFrame
    {
        /// <param name="ray">From the eye through the pointer; null while it points at nothing in the level.</param>
        /// <param name="isClicked">Whether the left button went down in this frame.</param>
        /// <param name="marked">The highlighted item whose marker is under the pointer; null for none.</param>
        public PointerFrame(Ray? ray, bool isClicked, SceneItem marked = null)
        {
            Ray = ray;
            IsClicked = isClicked;
            Marked = marked;
        }

        public Ray? Ray { get; }

        public bool IsClicked { get; }

        public SceneItem Marked { get; }
    }

    /// <summary>Decides, frame by frame, which item is pointed at and whether a click takes an exit.</summary>
    internal sealed class HoverTracker
    {
        // For this many frames of a new level no click takes an exit: one that was made while the level was on its way,
        // such as the second of a double click, arrives a frame after the level is first seen.
        private const int SETTLING_FRAMES = 2;

        private MapInspection inspection;
        private int framesSeen;

        /// <summary>
        /// Finds what is pointed at, and tells the inspection. A marker under the pointer goes before what the pointer's
        /// ray meets.
        /// </summary>
        /// <returns>
        /// The exit that the click takes, or null. It takes only one that was pointed at in the frame before, so that
        /// its box has said where the click leads.
        /// </returns>
        public SceneItem Update(MapInspection current, in PointerFrame frame)
        {
            if (current != inspection)
            {
                inspection = current;
                framesSeen = 0;
            }

            framesSeen++;
            SceneItem before = current.Hovered;
            SceneItem now = frame.Ray is Ray ray ? frame.Marked ?? current.Pick(ray) : null;
            current.Hovered = now;
            return framesSeen > SETTLING_FRAMES && frame.IsClicked && now == before && TooltipContent.LeadsToMap(now)
                ? now : null;
        }
    }
}
