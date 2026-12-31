using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Leading
{
    /// <summary>
    /// The view of the leader in one level: who has it, which way the player looks, and what is shown of that.
    /// </summary>
    internal sealed class LeaderViewRun : ILeaderViewRun
    {
        // How far down the look is as a level begins, and how far up or down it goes from behind, in degrees.
        private const float FIRST_PITCH = 15f;
        private const float FARTHEST_PITCH = 70f;

        // How much of the way to the look the angles shown go in a frame.
        private const float ANGLES_SHARE = 0.8f;

        private readonly Level level;
        private readonly Clock clock;
        private readonly Holds holds;
        private readonly Views views;
        private readonly Pointer pointer;
        private readonly ViewVariables variables;
        private readonly ViewSettings settings;
        private readonly Lens lens;
        private readonly Vantage vantage;
        private readonly Nearby near;
        private readonly LookBounds bounds = new LookBounds();
        private readonly Headway headway;

        // Where the player looks, and what is shown.
        private Gaze look;
        private Gaze shownLook;
        private Vector3 shownPlace;

        // Whether somebody has led in this level.
        private bool hasBegun;

        // Who had the view, or him, in the frame before; Walking for nobody else.
        private Holder before;

        // Whether the last frame was out of his own eyes, and whether the next one is the first of them.
        private bool isInHisEyes;
        private bool isFirstInHisEyes;

        public LeaderViewRun(
            Level level, Clock clock, Holds holds, Views views, Pointer pointer, ViewVariables variables,
            ViewSettings settings, Lens lens)
        {
            this.level = level;
            this.clock = clock;
            this.holds = holds;
            this.views = views;
            this.pointer = pointer;
            this.variables = variables;
            this.settings = settings;
            this.lens = lens;
            vantage = new Vantage(level);
            near = new Nearby(level);
            headway = new Headway(level);
            shownPlace = views[Holder.Walking].Place;
            shownLook = new Gaze(views[Holder.Walking].Angles);
            if (level.Leader != null)
            {
                Begin(level.Leader);
            }

            if (level.IsSeenFromHisEyes)
            {
                // A level of a save goes on as it was seen.
                isFirstInHisEyes = true;
            }

            Write();
        }

        public float Yaw => look.Yaw;

        public IReadOnlyList<Entity> Near => near.Entities;

        public Entity Unseen { get; private set; }

        public bool IsFromHisEyes
        {
            get => level.IsSeenFromHisEyes;
            set
            {
                if (value && !level.IsSeenFromHisEyes)
                {
                    isFirstInHisEyes = true;
                    bounds.Reset();
                }

                level.IsSeenFromHisEyes = value;
            }
        }

        /// <summary>From now on he looks only so far to the sides. From behind it does nothing.</summary>
        public void KeepYaw(Arc arc) => bounds.Yaws = IsFromHisEyes ? arc : bounds.Yaws;

        /// <summary>The same up and down.</summary>
        public void KeepPitch(Arc arc) => bounds.Pitches = IsFromHisEyes ? arc : bounds.Pitches;

        public void Frame(bool isLed)
        {
            if (clock.Seconds <= 0f)
            {
                return;
            }

            lens.Advance(clock.Seconds);
            headway.Update();
            Entity him = level.Leader;
            if (him != null)
            {
                Follow(him, isLed);
            }
            else
            {
                Unseen = null;
            }

            FindNear();
            Write();
        }

        public void Center()
        {
            Entity him = level.Leader;
            if (him != null && hasBegun)
            {
                CatchUp(him);
                look = isInHisEyes ? look : AsHeFaces(him).Pitched(0f);
            }
        }

        public void Zip()
        {
            Entity him = level.Leader;
            if (him != null && hasBegun)
            {
                CatchUp(him);
                look = WhoHasIt() == Holder.Walking ? look : AsHeFaces(him);
                ShowAtOnce(him);
                Write();
            }
        }

        // Whose the view is now. A scene that has him has it too, as far as this view goes.
        private Holder WhoHasIt()
        {
            Holder holder = holds.Of(Things.View);
            return holder == Holder.Walking && holds.Of(Things.Leader) == Holder.Scene ? Holder.Scene : holder;
        }

        private void Follow(Entity him, bool isLed)
        {
            if (!hasBegun)
            {
                Begin(him);
            }

            CatchUp(him);
            before = WhoHasIt();
            if (IsFromHisEyes)
            {
                LookOutOfHisEyes(him);
            }
            else
            {
                LookFromBehind(him, isLed);
            }
        }

        private void Begin(Entity him)
        {
            hasBegun = true;
            settings.Begin(him);
            look = AsHeFaces(him).Pitched(FIRST_PITCH);
            ShowAtOnce(him);
        }

        // What has ended since the last frame: that he looked out of his own eyes, and that somebody else had the view.
        private void CatchUp(Entity him)
        {
            if (isInHisEyes && !IsFromHisEyes)
            {
                isInHisEyes = false;
                look = new Gaze(look.Angles).Within(FARTHEST_PITCH);
                settings.Renew();
            }

            if (before != Holder.Walking && WhoHasIt() == Holder.Walking)
            {
                TakeBack(him, before);
                before = Holder.Walking;
            }
        }

        private void TakeBack(Entity him, Holder from)
        {
            look = AsHeFaces(him);
            settings.Renew();
            if (!isInHisEyes && (from == Holder.Talk || from == Holder.Battle))
            {
                // It goes on from where the other looked.
                shownPlace = views[from].Place;
                shownLook = new Gaze(views[from].Angles);
                look = look.Pitched(from == Holder.Talk ? 0f : shownLook.Within(FARTHEST_PITCH).Pitch);
            }
        }

        private void LookOutOfHisEyes(Entity him)
        {
            isInHisEyes = true;
            if (isFirstInHisEyes)
            {
                isFirstInHisEyes = false;
                look = look.Pitched(0f);
            }

            if (before != Holder.Walking)
            {
                look = AsHeFaces(him);
            }
            else
            {
                look = bounds.Keep(variables.Turn(look, pointer.Step));
                if (!LeaderWalkRun.IsDriven(him, holds))
                {
                    him.StepTo(him.Place, new Vector3(0f, look.Yaw, 0f));
                }
            }

            ShowAtOnce(him);
        }

        private void LookFromBehind(Entity him, bool isLed)
        {
            if (before != Holder.Walking)
            {
                look = AsHeFaces(him);
                ShowAtOnce(him);
                return;
            }

            settings.Update(him, isLed);
            if (isLed)
            {
                look = variables.Turn(look, pointer.Step);
            }
            else if (holds.Of(Things.Pointer) == Holder.Walking)
            {
                look = variables.TurnAtSides(look, pointer, headway.Length);
            }

            look = look.Within(FARTHEST_PITCH);
            ShowBehind(him, PlaceShare());
            shownLook = shownLook.Towards(look, ANGLES_SHARE);
        }

        // Shows the view where it belongs, without trailing.
        private void ShowAtOnce(Entity him)
        {
            if (isInHisEyes)
            {
                shownPlace = vantage.Eyes(Drawn(him));
                Unseen = him;
            }
            else
            {
                ShowBehind(him, 1f);
            }

            shownLook = look;
        }

        // Shows the view a share of the way further to its place behind him.
        private void ShowBehind(Entity him, float share)
        {
            float ahead = variables.Ahead;
            Vector3 point = vantage.Before(vantage.Over(him, Drawn(him), variables.Lift), look, ahead);
            Vector3 own = vantage.Behind(point, look, variables.Distance + ahead);
            shownPlace = vantage.OutOfWall(point, Vector3.Lerp(shownPlace, own, share));
            Unseen = null;
        }

        // The share of the way that the place goes in this frame.
        private float PlaceShare()
        {
            float lag = variables.Lag;
            if (!(lag > 0f))
            {
                return 1f;
            }

            const float STEEP = 3f;
            float part = MathF.Min(1f, 1f / lag + MathF.PI * clock.Seconds);
            return part * part * (STEEP - 2f * part);
        }

        // The place where he is drawn, on his way from one tick to the next.
        private Vector3 Drawn(Entity him) => Vector3.Lerp(him.PlaceBefore, him.PlaceNext, clock.Share);

        // The look turned the way he faces, as he is drawn too.
        private Gaze AsHeFaces(Entity him)
        {
            Gaze facedBefore = look.Yawed(him.AnglesBefore.Y);
            return facedBefore.Towards(look.Yawed(him.AnglesNext.Y), clock.Share);
        }

        private void FindNear()
        {
            near.Clear();
            if (hasBegun && !isInHisEyes && holds.Of(Things.View) == Holder.Walking)
            {
                near.Find(shownPlace);
            }
        }

        private void Write() => views[Holder.Walking] = new Eye(shownPlace, shownLook.Angles, lens.Angle);
    }
}
