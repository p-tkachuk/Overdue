using System;
using Overdue.Levels;
using Overdue.Models;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>A thing of the level that is drawn as a model.</summary>
    internal sealed class ModelThing : IDisposable
    {
        private readonly Entity thing;
        private readonly bool hasFace;

        /// <param name="look">That of the model.</param>
        /// <param name="drawn">Is its own from now on.</param>
        public ModelThing(Entity thing, LookForm look, DrawnModel drawn)
        {
            this.thing = thing;
            hasFace = look.Form.Model.HasFace;
            Drawn = drawn;
            drawn.Arrange(thing.Look.Blend, thing.Look.Glow > 0);
        }

        public DrawnModel Drawn { get; }

        public int Number => thing.Number;

        /// <summary>Where it is in the map for one who sorts it: its place, moved by its offset.</summary>
        public MapVector SortedAt { get; private set; }

        /// <summary>Shows it as it is now, or not at all when it cannot be seen.</summary>
        public void Show(in ThingFrame frame)
        {
            var now = new ThingLook(thing, frame.Shown);
            if (!thing.Look.IsHidden && thing != frame.Shown.Unseen && now.IsThere && IsInView(frame))
            {
                Drawn.Show(thing.Look.Face, thing.Look.Lighting, now, frame);
            }
            else
            {
                Drawn.Hide();
            }
        }

        public void Dispose() => Drawn.Dispose();

        private bool IsInView(in ThingFrame frame)
        {
            Look now = thing.Look;
            MapVector at = OnTheWay.PlaceOf(thing, frame.Share);
            SortedAt = at + now.Offset;
            Drawn.Stand(
                new Stance(
                    at, OnTheWay.AnglesOf(thing, frame.Share), OnTheWay.ScaleOf(thing, frame.Share), now.Offset,
                    now.ScalesWhole),
                now.Moment);

            // Nobody says how far a face reaches out of the model's box.
            return (HasOpenFace() || frame.Camera.MaySee(Drawn.Bounds))
                && (frame.Sight.CanSee(thing, frame.Share)
                    || frame.GoesByDrawn(thing) && frame.Sight.CanSee(Drawn.Bounds));
        }

        private bool HasOpenFace()
        {
            if (!hasFace)
            {
                return false;
            }

            foreach (float open in thing.Look.Face)
            {
                if (open != 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
