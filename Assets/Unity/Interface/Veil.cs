using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Interface
{
    /// <summary>One colour over all that has been drawn before it.</summary>
    internal sealed class Veil : IDisposable
    {
        private const int CORNERS = 3;

        // The passes of Veil.shader.
        private const int MIXED = 0;
        private const int ADDED = 1;

        private static readonly int COLOR = Shader.PropertyToID("_Color");

        private readonly Material material;
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        private int pass;

        public Veil(Shader shader) => material = CoreUtils.CreateEngineMaterial(shader);

        public bool IsSeen { get; private set; }

        /// <param name="color">Red, green, blue and how strong it is.</param>
        /// <param name="isAdded">Whether it only makes brighter what is there.</param>
        public void Take(System.Numerics.Vector4 color, bool isAdded)
        {
            IsSeen = color.W > 0;
            pass = isAdded ? ADDED : MIXED;
            properties.SetVector(COLOR, new Vector4(color.X, color.Y, color.Z, color.W));
        }

        public void Draw(RasterCommandBuffer commands)
        {
            if (IsSeen)
            {
                commands.DrawProcedural(
                    Matrix4x4.identity, material, pass, MeshTopology.Triangles, CORNERS, 1, properties);
            }
        }

        public void Dispose() => CoreUtils.Destroy(material);
    }
}
