using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>
    /// A bug as the seven nodes of the hexagon, large and in its colour those that it has. All are one mesh, so that a
    /// whole box of bugs is cheap.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class HexGlyph : MaskableGraphic
    {
        // How far the outer nodes are from the middle, and how large a node is, by half the size of the picture.
        private const float REACH = 0.7f;
        private const float DOT = 0.27f;
        private const float SMALL_DOT = DOT * 0.6f;
        private const int CORNERS = 10;

        private const float SIXTH = Mathf.PI / 3f;

        private Nodes nodes;

        public static HexGlyph Create(Transform parent)
        {
            var glyph = UiKit.CreateRect("Bug", parent).gameObject.AddComponent<HexGlyph>();
            glyph.raycastTarget = false;
            return glyph;
        }

        /// <summary>Where a node is, y counted upwards, when the outer ones are 1 from the middle.</summary>
        public static Vector2 PlaceOf(int node)
        {
            // The first is right and below, and the others go round from there with the clock.
            float angle = -node * SIXTH;
            return node == 0 ? Vector2.zero : new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        /// <param name="bug">Null to hide it.</param>
        public void Show(Bug? bug)
        {
            gameObject.SetActive(bug != null);
            if (bug is Bug shown)
            {
                color = BugColors.OfKind(shown.Kind);
                nodes = shown.Nodes;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = GetPixelAdjustedRect();
            float half = Mathf.Min(area.width, area.height) / 2f;
            for (int node = 0; node < Bug.NODES; node++)
            {
                bool isThere = (nodes & (Nodes)(1 << node)) != 0;
                Vector2 middle = area.center + PlaceOf(node) * (half * REACH);
                AddDot(mesh, middle, half * (isThere ? DOT : SMALL_DOT), isThere ? color : LINE_STRONG);
            }
        }

        private static void AddDot(VertexHelper mesh, Vector2 middle, float radius, Color32 shade)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(middle, shade, Vector2.zero);
            for (int corner = 0; corner < CORNERS; corner++)
            {
                float angle = corner * 2f * Mathf.PI / CORNERS;
                mesh.AddVert(middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, shade, Vector2.zero);
                mesh.AddTriangle(first, first + 1 + corner, first + 1 + (corner + 1) % CORNERS);
            }
        }
    }
}
