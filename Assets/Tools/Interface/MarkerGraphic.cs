using System;
using System.Collections.Generic;
using UnityEngine;

namespace Overdue.Tools.Interface
{
    /// <summary>One dot, or one arrow when it has a direction, in the canvas units of the marker overlay.</summary>
    public readonly struct MarkerShape : IEquatable<MarkerShape>
    {
        public MarkerShape(Vector2 center, float radius, Color32 color, Vector2 direction = default)
        {
            Center = center;
            Radius = radius;
            Color = color;
            Direction = direction;
        }

        public Vector2 Center { get; }
        public float Radius { get; }
        public Color32 Color { get; }

        /// <summary>The way an arrow points, of length 1; zero for a dot.</summary>
        public Vector2 Direction { get; }

        public bool IsArrow => Direction != Vector2.zero;

        public bool Equals(MarkerShape other) => Center.Equals(other.Center) && Radius.Equals(other.Radius)
            && Direction.Equals(other.Direction) && Color.r == other.Color.r && Color.g == other.Color.g
            && Color.b == other.Color.b && Color.a == other.Color.a;

        public override bool Equals(object other) => other is MarkerShape shape && Equals(shape);

        public override int GetHashCode() => Center.GetHashCode() ^ Radius.GetHashCode();
    }

    /// <summary>
    /// All markers of the overlay in one mesh, so that thousands of them cost one object. Its rect must start at
    /// the screen's lower left corner with the pivot there.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MarkerGraphic : UnityEngine.UI.MaskableGraphic
    {
        public const int CORNERS_PER_DOT = 8;
        public const int VERTICES_PER_DOT = 2 * CORNERS_PER_DOT;
        public const int VERTICES_PER_ARROW = 6;
        private const float OUTLINE = 2f;

        private static readonly Color32 OUTLINE_COLOR = new Color32(0, 0, 0, 210);

        private readonly List<MarkerShape> shapes = new List<MarkerShape>();

        public int ShapeCount => shapes.Count;

        /// <summary>
        /// Draws these shapes, the later over the earlier. All of them together must stay below the 65,000
        /// vertices one uGUI mesh can hold.
        /// </summary>
        public void Show(List<MarkerShape> next)
        {
            if (IsSame(next))
            {
                return;
            }

            shapes.Clear();
            shapes.AddRange(next);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vertices)
        {
            vertices.Clear();
            foreach (MarkerShape shape in shapes)
            {
                if (shape.IsArrow)
                {
                    AddArrow(vertices, shape.Center, shape.Direction, shape.Radius + OUTLINE, OUTLINE_COLOR);
                    AddArrow(vertices, shape.Center, shape.Direction, shape.Radius, shape.Color);
                }
                else
                {
                    AddDot(vertices, shape.Center, shape.Radius + OUTLINE, OUTLINE_COLOR);
                    AddDot(vertices, shape.Center, shape.Radius, shape.Color);
                }
            }
        }

        private static void AddDot(
            UnityEngine.UI.VertexHelper vertices, Vector2 center, float radius, Color32 color)
        {
            int first = vertices.currentVertCount;
            for (int corner = 0; corner < CORNERS_PER_DOT; corner++)
            {
                // Clockwise, as uGUI's own quads run.
                float angle = -2f * Mathf.PI * corner / CORNERS_PER_DOT;
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                vertices.AddVert(center + offset, color, Vector4.zero);
            }

            for (int corner = 1; corner + 1 < CORNERS_PER_DOT; corner++)
            {
                vertices.AddTriangle(first, first + corner, first + corner + 1);
            }
        }

        private static void AddArrow(
            UnityEngine.UI.VertexHelper vertices, Vector2 center, Vector2 direction, float radius, Color32 color)
        {
            int first = vertices.currentVertCount;
            var side = new Vector2(-direction.y, direction.x);
            Vector2 back = center - direction * (radius * 0.7f);
            vertices.AddVert(center + direction * radius, color, Vector4.zero);
            vertices.AddVert(back - side * (radius * 0.8f), color, Vector4.zero);
            vertices.AddVert(back + side * (radius * 0.8f), color, Vector4.zero);
            vertices.AddTriangle(first, first + 1, first + 2);
        }

        // An unmoved camera gives the same shapes every frame; the mesh then need not be built again.
        private bool IsSame(List<MarkerShape> next)
        {
            if (next.Count != shapes.Count)
            {
                return false;
            }

            for (int index = 0; index < next.Count; index++)
            {
                if (!next[index].Equals(shapes[index]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
