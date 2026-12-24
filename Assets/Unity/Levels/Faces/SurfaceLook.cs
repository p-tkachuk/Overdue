using System;
using Overdue.Maps;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// How a surface of the map looks at a time: the materials that all faces with it are drawn with. It owns them, and
    /// not the pictures.
    /// </summary>
    internal sealed class SurfaceLook : IDisposable
    {
        private const string CUT_OUT = "_CUT_OUT";
        private const string SEE_THROUGH = "_SEE_THROUGH";
        private const string WATER = "_WATER";

        private static readonly int PICTURE = Shader.PropertyToID("_Picture");
        private static readonly int LIGHT = Shader.PropertyToID("_Light");
        private static readonly int OPACITY = Shader.PropertyToID("_Opacity");
        private static readonly int DRIFT = Shader.PropertyToID("_Drift");
        private static readonly int SHADE = Shader.PropertyToID("_Shade");
        private static readonly int PHASES = Shader.PropertyToID("_Phases");
        private static readonly int LIFT = Shader.PropertyToID("_Lift");
        private static readonly int SHOWN = Shader.PropertyToID("_Shown");
        private static readonly int KEPT = Shader.PropertyToID("_Kept");

        private readonly Surface surface;
        private readonly LevelPicture[] pictures;
        private readonly Material ofWorld;
        private readonly Material ofBodies;
        private int turn;
        private Vector4 lift;

        /// <param name="pictures">Those of the surface, in its order.</param>
        /// <param name="light">The lightmaps of all faces.</param>
        public SurfaceLook(Surface surface, LevelPicture[] pictures, Shader shader, Texture light)
        {
            this.surface = surface;
            this.pictures = pictures;
            ofWorld = MakeMaterial(shader, light, IsSeenThrough ? DrawingOrder.SEEN_THROUGH : DrawingOrder.WORLD);

            // The bodies differ only in when they are drawn, and what is seen through is all drawn together.
            ofBodies = IsSeenThrough ? ofWorld : MakeMaterial(shader, light, DrawingOrder.BODIES);
            Moving = pictures[0] as MovingPicture;
            SetLift(0f);
        }

        public bool IsSeenThrough => surface.Cover == Cover.SeeThrough;

        /// <summary>Whether it changes by itself as the time goes on.</summary>
        public bool IsChanging =>
            surface.IsWater || surface.Drift != 0 || pictures.Length > 1 || Moving != null;

        /// <summary>The picture that it shows now if that is one that moves, or else null.</summary>
        public MovingPicture Moving { get; private set; }

        /// <summary>The most meters that a corner is lifted or lowered now.</summary>
        public float Lift { get; private set; }

        public Material MaterialOf(bool isWorld) => isWorld ? ofWorld : ofBodies;

        /// <param name="swell">How much a quake raises the waves.</param>
        public void Show(double seconds, float swell)
        {
            Set(ofWorld, seconds);
            Set(ofBodies, seconds);
            ShowPicture((int)Remainder(Math.Floor(seconds * surface.PicturesPerSecond), pictures.Length));
            if (surface.IsWater)
            {
                SetLift(swell);
            }
        }

        public void Dispose()
        {
            CoreUtils.Destroy(ofWorld);
            CoreUtils.Destroy(ofBodies);
        }

        private static double Remainder(double value, double divisor) =>
            value - Math.Floor(value / divisor) * divisor;

        private Material MakeMaterial(Shader shader, Texture light, int queue)
        {
            Material material = UnityObjects.MakeMaterial(shader, surface.Pictures[0], queue);
            material.SetTexture(PICTURE, pictures[0].Texture);
            material.SetTexture(LIGHT, light);
            material.SetFloat(OPACITY, surface.Opacity);
            material.SetVector(
                SHADE, surface.IsWater && surface.IsWaveShaded ? WaterWaves.SHADE : new Vector4(surface.Brightness, 0));
            if (surface.IsWater)
            {
                material.EnableKeyword(WATER);
            }

            if (surface.Cover == Cover.CutOut)
            {
                material.EnableKeyword(CUT_OUT);
            }
            else if (IsSeenThrough)
            {
                material.EnableKeyword(SEE_THROUGH);
                material.SetFloat(SHOWN, (float)BlendMode.SrcAlpha);
                material.SetFloat(KEPT, (float)BlendMode.OneMinusSrcAlpha);
            }

            return material;
        }

        private void Set(Material material, double seconds)
        {
            // Whole pictures more or less show the same, and the graphics card could not tell apart so large numbers.
            var drift = (float)Remainder(seconds * surface.Drift, 1);
            material.SetVector(DRIFT, new Vector4(drift, surface.IsWater ? drift : 0));
            if (surface.IsWater)
            {
                material.SetVector(PHASES, WaterWaves.PhasesAt(seconds));
            }
        }

        private void ShowPicture(int index)
        {
            if (index != turn)
            {
                turn = index;
                Moving = pictures[index] as MovingPicture;
                ofWorld.SetTexture(PICTURE, pictures[index].Texture);
                ofBodies.SetTexture(PICTURE, pictures[index].Texture);
            }
        }

        private void SetLift(float swell)
        {
            Vector4 now = surface.IsWater ? WaterWaves.Lift(surface.Wave, swell) : Vector4.zero;
            if (now != lift)
            {
                lift = now;
                Lift = WaterWaves.MostOf(now);
                ofWorld.SetVector(LIFT, now);
                ofBodies.SetVector(LIFT, now);
            }
        }
    }
}
