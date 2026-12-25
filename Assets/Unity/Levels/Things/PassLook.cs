using System;
using Overdue.Models;
using UnityEngine;
using MapVector2 = System.Numerics.Vector2;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// How a pass of a model looks in a level, for all things that are drawn with it: its picture, how far that has
    /// moved, and the materials for the ways in which it can be drawn.
    /// </summary>
    internal sealed class PassLook
    {
        // The seconds by which the picture moves on at most from one frame to the next.
        private const float MOST_SECONDS = 0.1f;

        // So many pictures beyond the rim nothing but the rim is seen, however far it goes on.
        private const double FAR_BEYOND = 1000;

        private static readonly int BLENDS = Enum.GetValues(typeof(Blend)).Length;

        private readonly Pass pass;
        private readonly LevelPicture picture;
        private readonly ModelMaterials materials;

        // By the blend of a whole thing, for the solid ones first and then for the sorted ones. Covers stands for a
        // thing that is drawn as its model says. Null for those that nobody has asked for.
        private readonly Material[] made = new Material[2 * BLENDS];

        // How far it has moved by itself, in pictures.
        private double driftAcross;
        private double driftDown;

        // The frame in which it was drawn last.
        private long drawnIn;

        public PassLook(Pass pass, LevelPicture picture, ModelMaterials materials)
        {
            this.pass = pass;
            this.picture = picture;
            this.materials = materials;
        }

        /// <param name="ofThing">
        /// <see cref="Blend.Covers"/> for a thing that is drawn as its model says; or else how the whole thing is seen
        /// through.
        /// </param>
        /// <param name="isSorted">Whether it is drawn with what is sorted.</param>
        public Material MaterialFor(Blend ofThing, bool isSorted)
        {
            int index = (int)ofThing + (isSorted ? BLENDS : 0);
            if (made[index] == null)
            {
                Pass shown = ofThing == Blend.Covers ? pass : SeenThrough(ofThing);
                made[index] = materials.Make(
                    shown, picture, isSorted ? DrawingOrder.SEEN_THROUGH : DrawingOrder.THINGS);
            }

            return made[index];
        }

        /// <summary>
        /// To be told of each frame in which something is drawn with it: only then its picture moves.
        /// </summary>
        /// <param name="frame">A number that goes up from frame to frame, from 1 on.</param>
        /// <param name="passed">How many seconds have gone by since the last frame.</param>
        public void Draw(long frame, float passed)
        {
            if (drawnIn == frame)
            {
                return;
            }

            drawnIn = frame;
            float seconds = Math.Min(passed, MOST_SECONDS);
            driftAcross += (double)pass.Drift.X * seconds;
            driftDown += (double)pass.Drift.Y * seconds;
            if (picture is MovingPicture moving)
            {
                moving.IsSeen = true;
            }
        }

        /// <summary>How far the picture is moved on now, in pictures.</summary>
        /// <param name="perSecond">The drift of the thing.</param>
        /// <param name="seconds">The time in the level.</param>
        public Vector2 DriftWith(MapVector2 perSecond, double seconds) => new Vector2(
            Shorten(driftAcross + perSecond.X * seconds), Shorten(driftDown + perSecond.Y * seconds));

        private Pass SeenThrough(Blend blend) => new Pass(
            pass.Picture, blend, pass.AlphaTest, DepthTest.NotBehind, false, pass.Sides, pass.Light, pass.Layout,
            pass.IsRepeated);

        // Shows the same, by a number that the graphics card can tell from its neighbours after hours, too.
        private float Shorten(double drift) =>
            (float)(pass.IsRepeated ? drift - Math.Floor(drift) : Math.Clamp(drift, -FAR_BEYOND, FAR_BEYOND));
    }
}
