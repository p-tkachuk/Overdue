using System;
using Overdue.Models;
using Overdue.Showing;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>The pointer that floats in the level, with its trail. It is always at full light.</summary>
    internal sealed class PointerThing : IDisposable
    {
        private readonly ThingMaker maker;

        // How the model is written that it has; null for none.
        private readonly string model;

        // It has no face that could move.
        private readonly float[] closedFace = new float[FaceChannel.COUNT];

        private bool isChosen;
        private LookForm look;
        private PointerTrail trail;

        /// <param name="model">As the game's data writes it; null for none.</param>
        public PointerThing(string model, ThingMaker maker)
        {
            this.model = model;
            this.maker = maker;
        }

        /// <summary>Null before it is made, and when it has no model.</summary>
        public DrawnModel Drawn { get; private set; }

        /// <summary>Has its model read, for later.</summary>
        public void AskAhead()
        {
            if (model != null)
            {
                maker.Models.Ahead(model);
            }
        }

        /// <summary>The look of its model, which is chosen once; null for none.</summary>
        public LookForm Choose()
        {
            if (!isChosen)
            {
                isChosen = true;
                look = model == null ? null : maker.Models.Get(model, out _);
            }

            return look;
        }

        /// <summary>Makes what it takes to draw it, unless that is there.</summary>
        public void Make()
        {
            if (trail != null)
            {
                return;
            }

            trail = maker.MakeTrail();
            if (Choose() != null)
            {
                Drawn = maker.MakeAtFullLight("Pointer", look);
                Drawn.Arrange(Blend.Covers, false);
            }
        }

        public void Show(in ThingFrame frame)
        {
            FloatingPointer now = frame.Shown.Pointer;
            bool isShown = now != null && now.IsShown;
            trail.Show(isShown ? now.Trail : null);
            if (Drawn == null)
            {
                return;
            }

            if (isShown)
            {
                // Where it is said to be, there it is in this frame, in the first one of its model.
                Drawn.Stand(new Stance(now.Place, now.Angles, new MapVector(now.Scale)), new Moment(0));

                // Nobody gives it a light, an alpha or a drift.
                Drawn.Show(closedFace, default(Lighting), default(ThingLook), frame);
            }
            else
            {
                Drawn.Hide();
            }
        }

        public void Dispose()
        {
            Drawn?.Dispose();
            trail?.Dispose();
        }
    }
}
