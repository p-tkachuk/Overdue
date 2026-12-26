using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// The meshes that patches are drawn with. They say only which corner each of their own is, so that all who draw
    /// about as many patches share one. It owns them.
    /// </summary>
    internal sealed class PatchMeshes : IDisposable
    {
        private const int CORNERS = PatchNumbers.CORNERS;

        // The two triangles of a patch.
        private static readonly int[] TRIANGLES = { 0, 1, 2, 0, 2, 3 };

        private static readonly VertexAttributeDescriptor[] LAYOUT =
        {
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UInt32, 1),
        };

        // Each has room for twice as many as the one before it, and the first one for one.
        private readonly List<Mesh> bySize = new List<Mesh>();

        /// <summary>
        /// Makes all that are needed for so many patches, however these are shared out among those who draw them.
        /// </summary>
        public void MakeUpTo(int patches)
        {
            int last = IndexFor(patches);
            while (bySize.Count <= last)
            {
                bySize.Add(Make(1 << bySize.Count));
            }
        }

        /// <summary>One with room for so many patches. The shader leaves out what is too much.</summary>
        /// <param name="patches">Not more than <see cref="MakeUpTo"/> was told.</param>
        public Mesh For(int patches) => bySize[IndexFor(patches)];

        public void Dispose()
        {
            foreach (Mesh mesh in bySize)
            {
                CoreUtils.Destroy(mesh);
            }

            bySize.Clear();
        }

        private static int IndexFor(int patches)
        {
            int index = 0;
            while (1 << index < patches)
            {
                index++;
            }

            return index;
        }

        private static Mesh Make(int patches)
        {
            var corners = new uint[patches * CORNERS];
            for (int corner = 0; corner < corners.Length; corner++)
            {
                corners[corner] = (uint)corner;
            }

            var indices = new int[patches * TRIANGLES.Length];
            for (int index = 0; index < indices.Length; index++)
            {
                indices[index] = index / TRIANGLES.Length * CORNERS + TRIANGLES[index % TRIANGLES.Length];
            }

            Mesh mesh = UnityObjects.MakeMesh("Patches");
            mesh.SetVertexBufferParams(corners.Length, LAYOUT);
            mesh.SetVertexBufferData(corners, 0, 0, corners.Length, 0, UnityObjects.AS_GIVEN);
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            FaceMesh.Fill(mesh, indices, indices.Length);
            return mesh;
        }
    }
}
