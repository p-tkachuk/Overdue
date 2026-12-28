using System;
using Overdue.Showing;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// How patches with one paint look: the materials that they are drawn with. It owns them, and not the picture.
    /// </summary>
    internal sealed class PatchLook : IDisposable
    {
        private static readonly int PICTURE = Shader.PropertyToID("_Picture");
        private static readonly int KEPT = Shader.PropertyToID("_Kept");
        private static readonly int DEPTH_TEST = Shader.PropertyToID("_DepthTest");
        private static readonly int IN_FOG = Shader.PropertyToID("_InFog");

        private readonly PatchPaint paint;
        private readonly LevelPicture picture;
        private readonly Shader shader;

        // Null for those that nobody has asked for.
        private Material beforeBodies;
        private Material sorted;

        /// <param name="picture">That of the paint; null for the colour alone.</param>
        public PatchLook(PatchPaint paint, LevelPicture picture, Shader shader)
        {
            this.paint = paint;
            this.picture = picture;
            this.shader = shader;
        }

        /// <param name="isSorted">Whether it is for patches that are sorted with all that is seen through.</param>
        public Material MaterialFor(bool isSorted)
        {
            if (isSorted)
            {
                return sorted ??= Make(DrawingOrder.SEEN_THROUGH);
            }

            return beforeBodies ??= Make(DrawingOrder.PATCHES);
        }

        public void Dispose()
        {
            CoreUtils.Destroy(beforeBodies);
            CoreUtils.Destroy(sorted);
        }

        private static CompareFunction TestOf(PatchDepth depth) => depth switch
        {
            PatchDepth.InFront => CompareFunction.Less,
            PatchDepth.Behind => CompareFunction.Greater,
            PatchDepth.Always => CompareFunction.Always,
            _ => CompareFunction.LessEqual,
        };

        private Material Make(int queue)
        {
            Material material = UnityObjects.MakeMaterial(shader, "Patches", queue);
            if (picture != null)
            {
                material.SetTexture(PICTURE, picture.Texture);
            }

            BlendMode kept = paint.Blend == PatchBlend.Mixes ? BlendMode.OneMinusSrcAlpha : BlendMode.One;
            material.SetFloat(KEPT, (float)kept);
            material.SetFloat(DEPTH_TEST, (float)TestOf(paint.Depth));
            material.SetFloat(IN_FOG, paint.IsInFog ? 1f : 0f);
            return material;
        }
    }
}
