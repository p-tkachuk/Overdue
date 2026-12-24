using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Overdue.Maps;
using Overdue.Unity.Space;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Levels
{
    /// <summary>Makes the mesh of some faces, in the coordinates of the body that they belong to.</summary>
    internal static class FaceMesh
    {
        private static readonly VertexAttributeDescriptor[] LAYOUT =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 3),
        };

        /// <summary>A corner as the shader takes it: LAYOUT and the shader say what it consists of.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 Place;
            public Vector2 OnPicture;
            public Vector2 OnLight;
            public Vector4 Rim;
            public Vector3 Wave;
        }

        /// <param name="indices">Of the corners of all triangles, one face after the other.</param>
        public static Mesh Make(string name, IReadOnlyList<Face> faces, int[] indices, LightAtlas light)
        {
            Vertex[] vertices = faces.SelectMany(face => VerticesOf(face, light.PlaceOf(face))).ToArray();
            Mesh mesh = UnityObjects.MakeMesh(name);
            mesh.SetVertexBufferParams(vertices.Length, LAYOUT);
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Length, 0, UnityObjects.AS_GIVEN);
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            Fill(mesh, indices, indices.Length);
            return mesh;
        }

        /// <summary>Takes other triangles for the mesh, no more than it had at first.</summary>
        public static void Fill(Mesh mesh, int[] indices, int count)
        {
            mesh.SetIndexBufferData(indices, 0, 0, count, UnityObjects.AS_GIVEN);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, count), UnityObjects.AS_GIVEN);
        }

        /// <summary>The indices of the triangles of all faces, whose corners lie one after the other.</summary>
        public static int[] IndicesOf(IReadOnlyList<Face> faces)
        {
            var indices = new List<int>();
            int first = 0;
            foreach (Face face in faces)
            {
                foreach (int corner in face.Triangles)
                {
                    indices.Add(first + corner);
                }

                first += face.Corners.Count;
            }

            return indices.ToArray();
        }

        /// <summary>The box around all corners.</summary>
        public static Bounds BoundsOf(IReadOnlyList<Face> faces)
        {
            var bounds = new Bounds(MapSpace.ToUnityPosition(faces[0].Corners[0].Place), Vector3.zero);
            foreach (Face face in faces)
            {
                foreach (Corner corner in face.Corners)
                {
                    bounds.Encapsulate(MapSpace.ToUnityPosition(corner.Place));
                }
            }

            return bounds;
        }

        /// <summary>
        /// A box around a face with the middle that the map says it has, which can lie anywhere. Unity sorts by it.
        /// </summary>
        public static Bounds BoundsAroundMiddle(Face face)
        {
            Vector3 middle = MapSpace.ToUnityPosition(face.Middle);
            Vector3 reach = Vector3.zero;
            foreach (Corner corner in face.Corners)
            {
                Vector3 way = MapSpace.ToUnityPosition(corner.Place) - middle;
                reach = Vector3.Max(reach, new Vector3(Mathf.Abs(way.x), Mathf.Abs(way.y), Mathf.Abs(way.z)));
            }

            return new Bounds(middle, reach * 2);
        }

        private static IEnumerable<Vertex> VerticesOf(Face face, RectInt light)
        {
            const float HALF = 0.5f;
            var first = new Vector2(light.x, light.y);
            var rim = new Vector4(light.x + HALF, light.y + HALF, light.xMax - HALF, light.yMax - HALF);
            return face.Corners.Select(corner => new Vertex
            {
                Place = MapSpace.ToUnityPosition(corner.Place),
                OnPicture = new Vector2(corner.OnPicture.X, corner.OnPicture.Y),
                OnLight = first + new Vector2(corner.OnLight.X, corner.OnLight.Y),
                Rim = rim,
                Wave = WaterWaves.AtCorner(corner.Place),
            });
        }
    }
}
