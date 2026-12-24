using Overdue.Maps;
using Overdue.Unity.Space;
using UnityEngine;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>Tells all shaders at once how the fog is, also those of other parts: Fog.hlsl reads it.</summary>
    internal static class EverywhereFog
    {
        private static readonly int FOG = Shader.PropertyToID("_OverdueFog");

        public static void Show(in Fog fog)
        {
            MapVector color = MapVector.Clamp(fog.Color, MapVector.Zero, MapVector.One);
            Shader.SetGlobalVector(
                FOG, new Vector4(color.X, color.Y, color.Z, MapSpace.ToUnityPerDistance(fog.Density)));
        }

        public static void Clear() => Shader.SetGlobalVector(FOG, Vector4.zero);
    }
}
