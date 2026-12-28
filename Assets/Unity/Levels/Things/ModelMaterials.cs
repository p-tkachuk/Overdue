using System;
using System.Collections.Generic;
using Overdue.Models;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Levels
{
    /// <summary>Makes the materials that the passes of models are drawn with, and owns them.</summary>
    internal sealed class ModelMaterials : IDisposable
    {
        private const string WITHOUT_PICTURE = "Without a picture";

        // Between which alphas a pixel is drawn. The one above zero is the least that is told from it.
        private const float BELOW_ALL = -1f;
        private const float ABOVE_ZERO = 1e-30f;
        private const float HALF = 0.5f;
        private const float ABOVE_ALL = 2f;

        private static readonly int PICTURE = Shader.PropertyToID("_Picture");
        private static readonly int LAYOUT = Shader.PropertyToID("_Layout");
        private static readonly int STOPS_AT_RIM = Shader.PropertyToID("_StopsAtRim");
        private static readonly int LEAST_ALPHA = Shader.PropertyToID("_LeastAlpha");
        private static readonly int ALPHA_END = Shader.PropertyToID("_AlphaEnd");
        private static readonly int SHOWN = Shader.PropertyToID("_Shown");
        private static readonly int KEPT = Shader.PropertyToID("_Kept");
        private static readonly int DEPTH_TEST = Shader.PropertyToID("_DepthTest");
        private static readonly int WRITES_DEPTH = Shader.PropertyToID("_WritesDepth");
        private static readonly int LEFT_OUT = Shader.PropertyToID("_LeftOut");
        private static readonly int HAS_LINES = Shader.PropertyToID("_HasLines");

        private readonly Shader shader;
        private readonly List<Material> all = new List<Material>();

        public ModelMaterials(Shader shader)
        {
            this.shader = shader;
        }

        /// <param name="picture">Null for one that shows the light alone.</param>
        /// <param name="hasLines">
        /// Whether there are lines one pixel wide among what is drawn with it: two triangles for each, with corners that
        /// have in place of their place on a picture by how much the number of the place of the line's other end is
        /// higher, and -1 or 1 for a side of the line. All other corners have 0 there.
        /// </param>
        public Material Make(Pass pass, LevelPicture picture, int queue, bool hasLines = false)
        {
            Material material = UnityObjects.MakeMaterial(shader, pass.Picture ?? WITHOUT_PICTURE, queue);
            all.Add(material);
            if (picture != null)
            {
                material.SetTexture(PICTURE, picture.Texture);
            }

            // All others have it from how the picture is kept.
            bool stopsAtRim = !pass.IsRepeated && picture is MovingPicture;
            material.SetFloat(STOPS_AT_RIM, stopsAtRim ? 1 : 0);
            material.SetFloat(LAYOUT, (float)pass.Layout);
            material.SetFloat(LEAST_ALPHA, LeastAlphaOf(pass.AlphaTest));
            material.SetFloat(ALPHA_END, pass.AlphaTest == AlphaTest.BelowHalf ? HALF : ABOVE_ALL);
            (BlendMode shown, BlendMode kept) = SharesOf(pass.Blend);
            material.SetFloat(SHOWN, (float)shown);
            material.SetFloat(KEPT, (float)kept);
            material.SetFloat(DEPTH_TEST, (float)TestOf(pass.DepthTest));
            material.SetFloat(WRITES_DEPTH, pass.WritesDepth ? 1 : 0);
            material.SetFloat(LEFT_OUT, (float)LeftOutOf(pass.Sides));
            material.SetFloat(HAS_LINES, hasLines ? 1 : 0);
            return material;
        }

        public void Dispose()
        {
            foreach (Material material in all)
            {
                CoreUtils.Destroy(material);
            }

            all.Clear();
        }

        private static float LeastAlphaOf(AlphaTest test) => test switch
        {
            AlphaTest.AboveZero => ABOVE_ZERO,
            AlphaTest.HalfOrMore => HALF,
            _ => BELOW_ALL,
        };

        // What the colour is multiplied by, and what that is multiplied by that is there already.
        private static (BlendMode, BlendMode) SharesOf(Blend blend) => blend switch
        {
            Blend.Mixes => (BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha),
            Blend.Adds => (BlendMode.SrcAlpha, BlendMode.One),
            Blend.Multiplies => (BlendMode.DstColor, BlendMode.Zero),
            _ => (BlendMode.One, BlendMode.Zero),
        };

        private static CompareFunction TestOf(DepthTest test) => test switch
        {
            DepthTest.InFront => CompareFunction.Less,
            DepthTest.Same => CompareFunction.Equal,
            _ => CompareFunction.LessEqual,
        };

        private static CullMode LeftOutOf(Sides sides) => sides switch
        {
            Sides.Front => CullMode.Back,
            Sides.Back => CullMode.Front,
            _ => CullMode.Off,
        };
    }
}
