using System;
using Overdue.Pictures;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Takes pictures of what a camera sees, with a camera of its own. So nothing is in them that is drawn into the
    /// picture of the first one alone: no window, no menu and no gamma.
    /// </summary>
    internal static class LevelPhotograph
    {
        private const int DEPTH_BITS = 24;
        private const int SMOOTHED_EDGES = 4;

        /// <summary>What is seen from where a camera is.</summary>
        /// <param name="fieldOfView">From the bottom to the top.</param>
        /// <param name="shape">How much wider than high it is what is seen. It is squeezed into the picture.</param>
        public static Picture Take(Camera seen, float fieldOfView, float shape, int width, int height)
        {
            var target = new RenderTexture(
                width, height, DEPTH_BITS, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
            {
                antiAliasing = SMOOTHED_EDGES,
            };
            var own = new GameObject("Photograph") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                Camera camera = own.AddComponent<Camera>();
                camera.CopyFrom(seen);
                camera.enabled = false;
                camera.targetTexture = target;
                camera.fieldOfView = fieldOfView;
                camera.aspect = shape;
                var more = own.AddComponent<UniversalAdditionalCameraData>();
                more.renderPostProcessing = false;
                more.renderShadows = false;
                camera.Render();
                return Read(target);
            }
            finally
            {
                CoreUtils.Destroy(own);
                target.Release();
                CoreUtils.Destroy(target);
            }
        }

        /// <summary>A picture that is black all over.</summary>
        public static Picture Black(int width, int height)
        {
            var pixels = new byte[width * height * Picture.PIXEL_SIZE];
            Fill(pixels);
            return new Picture(width, height, pixels, false);
        }

        private static Picture Read(RenderTexture from)
        {
            var copy = new Texture2D(from.width, from.height, TextureFormat.RGBA32, false, true);
            RenderTexture before = RenderTexture.active;
            try
            {
                RenderTexture.active = from;
                copy.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0, false);
                return new Picture(from.width, from.height, TopFirst(copy.GetRawTextureData(), from.width), false);
            }
            finally
            {
                RenderTexture.active = before;
                CoreUtils.Destroy(copy);
            }
        }

        // Unity has the lowest row first.
        private static byte[] TopFirst(byte[] pixels, int width)
        {
            int row = width * Picture.PIXEL_SIZE;
            var turned = new byte[pixels.Length];
            for (int from = 0, to = pixels.Length - row; to >= 0; from += row, to -= row)
            {
                Buffer.BlockCopy(pixels, from, turned, to, row);
            }

            Fill(turned);
            return turned;
        }

        // What the level leaves in the alpha means nothing.
        private static void Fill(byte[] pixels)
        {
            for (int at = Picture.PIXEL_SIZE - 1; at < pixels.Length; at += Picture.PIXEL_SIZE)
            {
                pixels[at] = byte.MaxValue;
            }
        }
    }
}
