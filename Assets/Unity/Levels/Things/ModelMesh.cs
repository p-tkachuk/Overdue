using System.Linq;
using System.Runtime.InteropServices;
using Overdue.Models;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Makes the mesh of a surface of a model. It has no places, only their numbers, so that all things with the model
    /// share it whatever they do.
    /// </summary>
    internal static class ModelMesh
    {
        private static readonly VertexAttributeDescriptor[] LAYOUT =
        {
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UInt32, 1),
        };

        /// <summary>A corner as the shader takes it: LAYOUT and the shader say what it consists of.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector4 Color;
            public Vector3 OnPictureAndAlpha;
            public uint Place;
        }

        /// <param name="surface">One with triangles.</param>
        public static Mesh Make(string name, ModelSurface surface)
        {
            Vertex[] vertices = surface.Corners.Select(corner => new Vertex
            {
                Color = corner.Color is { } color ? new Vector4(color.X, color.Y, color.Z, 1) : Vector4.zero,
                OnPictureAndAlpha = new Vector3(corner.OnPicture.X, corner.OnPicture.Y, corner.Alpha),
                Place = (uint)corner.Place,
            }).ToArray();
            int[] indices = surface.Triangles.ToArray();
            Mesh mesh = UnityObjects.MakeMesh(name);
            mesh.SetVertexBufferParams(vertices.Length, LAYOUT);
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Length, 0, UnityObjects.AS_GIVEN);
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            FaceMesh.Fill(mesh, indices, indices.Length);
            return mesh;
        }
    }
}
