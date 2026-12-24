using System;
using System.Linq;
using System.Runtime.InteropServices;
using Overdue.Maps;
using Overdue.Unity.Space;
using UnityEngine;
using UnityEngine.Rendering;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>A body that is fog. It stands where the map has it, and is drawn wherever the eye is.</summary>
    internal sealed class FogCloud : IDisposable
    {
        private static readonly int COLOR = Shader.PropertyToID("_Color");
        private static readonly int WEAKENING = Shader.PropertyToID("_Weakening");

        private static readonly VertexAttributeDescriptor[] LAYOUT =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 1),
        };

        private readonly FogBody body;
        private readonly Mesh mesh;
        private readonly Material material;

        /// <param name="parent">Where Unity has the level.</param>
        public FogCloud(FogBody body, Shader shader, Transform parent)
        {
            this.body = body;
            string name = $"Fog of body {body.Body}";
            MapVector color = MapVector.Clamp(body.Color, MapVector.Zero, MapVector.One);
            material = UnityObjects.MakeMaterial(shader, name, DrawingOrder.FOG_BODIES);
            material.SetVector(COLOR, new Vector4(color.X, color.Y, color.Z, 1));
            Vertex[] vertices = body.Corners.Select(corner => new Vertex
            {
                Place = MapSpace.ToUnityPosition(corner.Place),
                Strength = corner.Strength,
            }).ToArray();
            mesh = MakeMesh(name, vertices, body.Triangles.ToArray());
            UnityObjects.Draw(mesh, material, BoundsOf(vertices), parent);
        }

        /// <summary>A corner as the shader takes it.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 Place;
            public float Strength;
        }

        /// <param name="ticks">Of the level.</param>
        public void Show(long ticks)
        {
            float pulse = body.Pulse.Count > 0 ? body.Pulse[(int)(ticks % body.Pulse.Count)] : 0f;
            material.SetFloat(WEAKENING, body.Fade + pulse);
        }

        public void Dispose()
        {
            CoreUtils.Destroy(mesh);
            CoreUtils.Destroy(material);
        }

        private static Mesh MakeMesh(string name, Vertex[] vertices, int[] indices)
        {
            Mesh mesh = UnityObjects.MakeMesh(name);
            mesh.SetVertexBufferParams(vertices.Length, LAYOUT);
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Length, 0, UnityObjects.AS_GIVEN);
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            FaceMesh.Fill(mesh, indices, indices.Length);
            return mesh;
        }

        private static Bounds BoundsOf(Vertex[] vertices)
        {
            var bounds = new Bounds(vertices.Length > 0 ? vertices[0].Place : Vector3.zero, Vector3.zero);
            foreach (Vertex vertex in vertices)
            {
                bounds.Encapsulate(vertex.Place);
            }

            return bounds;
        }
    }
}
