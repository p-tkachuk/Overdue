using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Tools.Inspection
{
    /// <summary>Triangles gathered for one overlay mesh, in the map root's space.</summary>
    internal sealed class TriangleList
    {
        public List<Vector3> Corners { get; } = new List<Vector3>();

        /// <summary>One for each corner; zero where a rim is not to grow.</summary>
        public List<Vector3> Normals { get; } = new List<Vector3>();

        /// <summary>Three corners each, by their places in <see cref="Corners"/>.</summary>
        public List<int> Triangles { get; } = new List<int>();

        /// <summary>Adds a corner that belongs to the triangles in the order in which they come.</summary>
        public void Add(Vector3 corner, Vector3 normal)
        {
            Triangles.Add(Corners.Count);
            Corners.Add(corner);
            Normals.Add(normal);
        }

        public void Clear()
        {
            Corners.Clear();
            Normals.Clear();
            Triangles.Clear();
        }
    }

    /// <summary>
    /// One mesh of the inspection drawing under the map's root, with the materials that draw it, one after another
    /// as their render queues say. It is hidden while it has nothing to show.
    /// </summary>
    internal sealed class OverlayPart
    {
        private readonly GameObject owner;
        private readonly Mesh mesh;
        private bool hasContent;
        private bool isWanted = true;

        public OverlayPart(Transform parent, string name, params Material[] materials)
        {
            owner = new GameObject(name) { hideFlags = HideFlags.DontSave };
            owner.transform.SetParent(parent, false);
            mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            owner.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = owner.AddComponent<MeshRenderer>();
            // With more materials than the mesh has parts, each draws the one part again.
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            owner.SetActive(false);
        }

        /// <summary>Whether it may show; with nothing in it, it does not either way.</summary>
        public bool IsWanted
        {
            set
            {
                isWanted = value;
                Refresh();
            }
        }

        public void Show(TriangleList triangles)
        {
            Empty();
            hasContent = triangles.Triangles.Count > 0;
            if (hasContent)
            {
                mesh.SetVertices(triangles.Corners);
                mesh.SetNormals(triangles.Normals);
                mesh.SetTriangles(triangles.Triangles, 0);
            }

            Refresh();
        }

        /// <summary>Edges as InspectLines.shader draws them: for each a strip of two triangles.</summary>
        public void ShowLines(IReadOnlyList<(Vector3 Start, Vector3 End)> edges)
        {
            Empty();
            hasContent = edges.Count > 0;
            if (hasContent)
            {
                BuildStrips(edges, mesh);
            }

            Refresh();
        }

        public void Destroy()
        {
            CoreUtils.Destroy(mesh);
            CoreUtils.Destroy(owner);
        }

        // Each corner holds its own end, the other end, the side it moves to as seen from its own end, and the same
        // side as seen from the first end: from the second end the sides are the other way round.
        private static void BuildStrips(IReadOnlyList<(Vector3 Start, Vector3 End)> edges, Mesh into)
        {
            var corners = new List<Vector3>(edges.Count * 4);
            var otherEnds = new List<Vector3>(edges.Count * 4);
            var sides = new List<Vector2>(edges.Count * 4);
            var triangles = new List<int>(edges.Count * 6);
            foreach ((Vector3 start, Vector3 end) in edges)
            {
                int first = corners.Count;
                corners.Add(start);
                corners.Add(start);
                corners.Add(end);
                corners.Add(end);
                otherEnds.Add(end);
                otherEnds.Add(end);
                otherEnds.Add(start);
                otherEnds.Add(start);
                sides.Add(new Vector2(1f, 1f));
                sides.Add(new Vector2(-1f, -1f));
                sides.Add(new Vector2(1f, -1f));
                sides.Add(new Vector2(-1f, 1f));
                triangles.Add(first);
                triangles.Add(first + 3);
                triangles.Add(first + 2);
                triangles.Add(first);
                triangles.Add(first + 2);
                triangles.Add(first + 1);
            }

            into.SetVertices(corners);
            into.SetUVs(0, otherEnds);
            into.SetUVs(1, sides);
            into.SetTriangles(triangles, 0);
        }

        private void Empty()
        {
            mesh.Clear();
            // Many models together have more corners than 16 bits can number.
            mesh.indexFormat = IndexFormat.UInt32;
        }

        private void Refresh() => owner.SetActive(hasContent && isWanted);
    }

    /// <summary>The materials of the inspection drawing, made when they are asked for.</summary>
    internal sealed class InspectionMaterials
    {
        // Rims and lines lie over what is behind them; this much of the black rim lets it be told apart.
        private const float RIM_ALPHA = 0.75f;

        private static readonly int COLOR_PROPERTY = Shader.PropertyToID("_Color");
        private static readonly int RIM_COLOR_PROPERTY = Shader.PropertyToID("_HaloColor");
        private static readonly int EXPAND_PROPERTY = Shader.PropertyToID("_ExpandPixels");
        private static readonly int DEPTH_TEST_PROPERTY = Shader.PropertyToID("_ZTest");
        private static readonly int STENCIL_BIT_PROPERTY = Shader.PropertyToID("_StencilBit");
        private static readonly int STENCIL_TEST_PROPERTY = Shader.PropertyToID("_StencilComp");
        private static readonly int STENCIL_WRITE_PROPERTY = Shader.PropertyToID("_StencilPass");
        private static readonly int CORE_PROPERTY = Shader.PropertyToID("_CorePixels");
        private static readonly int RIM_WIDTH_PROPERTY = Shader.PropertyToID("_HaloPixels");
        private static readonly int PULL_PROPERTY = Shader.PropertyToID("_Pull");

        private readonly Shader fillShader;
        private readonly Shader lineShader;
        private readonly List<Material> made = new List<Material>();

        public InspectionMaterials(Shader fillShader, Shader lineShader)
        {
            this.fillShader = fillShader;
            this.lineShader = lineShader;
        }

        /// <summary>One colour over triangles.</summary>
        /// <param name="stencilBit">
        /// Triangles that share it tint each pixel once; 0 lets them lie over one another.
        /// </param>
        /// <param name="expandPixels">Grows the triangles along their normals, for a rim.</param>
        /// <param name="pull">How much nearer it counts for the depth test, as a part of its distance.</param>
        public Material Fill(
            Color shown, float alpha, CompareFunction depthTest, int queue, int stencilBit = 0,
            float expandPixels = 0f, float pull = 0f)
        {
            var material = Make(fillShader, queue);
            material.SetVector(COLOR_PROPERTY, Raw(shown, alpha));
            material.SetFloat(EXPAND_PROPERTY, expandPixels);
            material.SetFloat(DEPTH_TEST_PROPERTY, (float)depthTest);
            material.SetFloat(PULL_PROPERTY, pull);
            material.SetFloat(STENCIL_BIT_PROPERTY, stencilBit);
            material.SetFloat(
                STENCIL_TEST_PROPERTY,
                (float)(stencilBit == 0 ? CompareFunction.Always : CompareFunction.NotEqual));
            material.SetFloat(STENCIL_WRITE_PROPERTY, (float)(stencilBit == 0 ? StencilOp.Keep : StencilOp.Replace));
            return material;
        }

        /// <summary>Wire edges with a dark rim.</summary>
        /// <param name="pull">How much nearer they count for the depth test, as a part of their distance.</param>
        public Material Lines(
            Color shown, float corePixels, float rimPixels, CompareFunction depthTest, int queue, float pull = 0f)
        {
            var material = Make(lineShader, queue);
            material.SetVector(COLOR_PROPERTY, Raw(shown, 1f));
            material.SetVector(RIM_COLOR_PROPERTY, Raw(Color.black, RIM_ALPHA));
            material.SetFloat(CORE_PROPERTY, corePixels);
            material.SetFloat(RIM_WIDTH_PROPERTY, rimPixels);
            material.SetFloat(DEPTH_TEST_PROPERTY, (float)depthTest);
            material.SetFloat(PULL_PROPERTY, pull);
            return material;
        }

        public void Destroy()
        {
            made.ForEach(CoreUtils.Destroy);
            made.Clear();
        }

        // A vector, not a colour, as Unity may convert a colour.
        private static Vector4 Raw(Color shown, float alpha) => new Vector4(shown.r, shown.g, shown.b, alpha);

        private Material Make(Shader shader, int queue)
        {
            var material = new Material(shader) { hideFlags = HideFlags.DontSave, renderQueue = queue };
            made.Add(material);
            return material;
        }
    }
}
