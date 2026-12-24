using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Overdue.Tools.Interface
{
    /// <summary>Where a marked item falls on the screen.</summary>
    public readonly struct MarkerPoint
    {
        public MarkerPoint(int index, Vector2 position, float distance)
        {
            Index = index;
            Position = position;
            Distance = distance;
        }

        /// <summary>Which of the marked items it stands for.</summary>
        public int Index { get; }

        /// <summary>In screen pixels from the lower left corner.</summary>
        public Vector2 Position { get; }

        /// <summary>From the camera, in world units.</summary>
        public float Distance { get; }
    }

    /// <summary>The geometry of the on-screen overlay: markers, their labels and the tooltip.</summary>
    public static class ScreenLayout
    {
        // Markers closer together than this on the screen count as equally near the pointer.
        private const float SAME_SPOT_PIXELS = 1f;

        private const float METERS_WITH_DECIMAL = 10f;

        /// <param name="screenPoint">x and y in pixels, z the depth in front of the camera.</param>
        public static bool IsInView(Vector3 screenPoint, float nearestDepth, Rect view) =>
            screenPoint.z > nearestDepth && view.Contains(new Vector2(screenPoint.x, screenPoint.y));

        /// <summary>
        /// The point on the rim of the view that lies towards something outside it, also when that is behind the
        /// camera.
        /// </summary>
        /// <param name="cameraLocal">Its position as the camera sees it: x right, y up, z forward.</param>
        /// <param name="inset">How far inside the view's edge the rim is.</param>
        public static Vector2 EdgePoint(Vector3 cameraLocal, Rect view, float inset)
        {
            var direction = new Vector2(cameraLocal.x, cameraLocal.y);
            // Straight behind: either way round will do, so point down.
            direction = direction.sqrMagnitude > 1e-12f ? direction.normalized : Vector2.down;
            float halfWidth = Mathf.Max(0f, view.width * 0.5f - inset);
            float halfHeight = Mathf.Max(0f, view.height * 0.5f - inset);
            float toSide = Mathf.Abs(direction.x) > 1e-6f ? halfWidth / Mathf.Abs(direction.x) : float.MaxValue;
            float toTop = Mathf.Abs(direction.y) > 1e-6f ? halfHeight / Mathf.Abs(direction.y) : float.MaxValue;
            return view.center + direction * Mathf.Min(toSide, toTop);
        }

        /// <summary>
        /// A number that is the same for rim points close to each other, so that only one pointer is drawn for them.
        /// </summary>
        public static int EdgeBucket(Vector2 edgePoint, float bucketSize)
        {
            int column = Mathf.RoundToInt(edgePoint.x / bucketSize);
            int row = Mathf.RoundToInt(edgePoint.y / bucketSize);
            return column * 100003 + row;
        }

        /// <summary>
        /// Which of the points is under the pointer: the one nearest to it on the screen and, of those on the same
        /// spot, the one nearest to the camera. -1 when none is within <paramref name="radius"/> pixels.
        /// </summary>
        /// <param name="count">Only this many of the points, from the first, are looked at.</param>
        public static int FindUnder(
            IReadOnlyList<MarkerPoint> points, Vector2 pointer, float radius, int count = int.MaxValue)
        {
            int best = -1;
            float bestOffset = float.MaxValue;
            float bestDistance = float.MaxValue;
            for (int index = 0; index < points.Count && index < count; index++)
            {
                float offset = Vector2.Distance(points[index].Position, pointer);
                if (offset > radius)
                {
                    continue;
                }

                bool isCloser = offset < bestOffset - SAME_SPOT_PIXELS;
                bool isInFront = offset <= bestOffset + SAME_SPOT_PIXELS && points[index].Distance < bestDistance;
                if (best < 0 || isCloser || isInFront)
                {
                    best = index;
                    bestOffset = offset;
                    bestDistance = points[index].Distance;
                }
            }

            return best;
        }

        public static string DistanceText(float meters) => meters.ToString(
            meters < METERS_WITH_DECIMAL ? "0.0" : "0", CultureInfo.InvariantCulture) + " m";

        /// <summary>
        /// Where the upper left corner of the tooltip goes: below and right of the pointer, on the other side of it
        /// where there is no room, and always within the screen if the tooltip fits on it.
        /// </summary>
        /// <param name="offset">The gap between the pointer and the tooltip, each way.</param>
        public static Vector2 PlaceTooltip(Vector2 pointer, Vector2 size, Vector2 screen, Vector2 offset)
        {
            float left = pointer.x + offset.x;
            if (left + size.x > screen.x)
            {
                left = pointer.x - offset.x - size.x;
            }

            float top = pointer.y - offset.y;
            if (top - size.y < 0f)
            {
                top = pointer.y + offset.y + size.y;
            }

            return new Vector2(
                Mathf.Clamp(left, 0f, Mathf.Max(0f, screen.x - size.x)),
                Mathf.Clamp(top, Mathf.Min(size.y, screen.y), screen.y));
        }
    }
}
