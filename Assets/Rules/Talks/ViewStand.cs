using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Timing;

namespace Overdue.Talks
{
    /// <summary>
    /// Finds where the view of a talk is to stand and what it looks at, as everybody is drawn in this frame.
    /// </summary>
    internal sealed class ViewStand
    {
        // How high over somebody's place his middle is, round which the view stands.
        private const float MIDDLE = 24f;

        // How far off a wall it stands when no place is free.
        private const float OFF_WALL = 2f;

        private const float HALF_TURN = 180f;

        // What is tried one after the other when something is in the way: with each pitch all yaws beside the first.
        private static readonly float[] STEEPER_PITCHES = { -55f, -65f, -75f, -85f };
        private static readonly float[] YAWS_BESIDE = { 0f, 15f, -15f, 45f, -45f };

        private readonly Level level;
        private readonly Clock clock;
        private readonly ViewBox box;

        public ViewStand(Level level, Clock clock, ViewBox box)
        {
            this.level = level;
            this.clock = clock;
            this.box = box;
        }

        /// <summary>The point that it looks at.</summary>
        /// <param name="to">When it is missing the level has to have a leader.</param>
        public Vector3 PointOf(in ViewEnd to, ViewNumbers numbers)
        {
            if (to.IsMissing)
            {
                return DrawnPlaceOf(level.Leader) + new Vector3(0f, 0f, numbers.Lift)
                    + numbers.Ahead * ViewMath.DirectionOf(0f, DrawnYawOf(level.Leader));
            }

            if (to.Entity == null)
            {
                return to.Place;
            }

            Vector3 place = DrawnPlaceOf(to.Entity);
            return to.Entity.Stops switch
            {
                Stops.Box => place + new Vector3(0f, 0f, numbers.Lift),
                Stops.Body => place + (to.Entity.Lowest + to.Entity.Highest) / 2f,
                _ => place,
            };
        }

        /// <summary>The place where it is to stand.</summary>
        /// <param name="from">When it is missing the level has to have a leader.</param>
        /// <param name="point">The one that it looks at.</param>
        public Vector3 PlaceFor(in ViewEnd from, Vector3 point, ViewNumbers numbers)
        {
            if (!from.IsMissing && from.Entity == null)
            {
                return from.Place;
            }

            Entity entity = from.Entity ?? level.Leader;
            Vector3 place = DrawnPlaceOf(entity);
            if (!from.IsMissing && entity.Stops != Stops.Box)
            {
                return place;
            }

            Vector3 middle = place + new Vector3(0f, 0f, MIDDLE);
            float yaw = from.IsMissing ? DrawnYawOf(entity) + HALF_TURN : ViewMath.YawOf(middle - point);
            return FindRound(middle, yaw + numbers.Yaw, numbers);
        }

        private Vector3 FindRound(Vector3 middle, float yaw, ViewNumbers numbers)
        {
            // When none is free it is the one to which it gets farthest, and the middle when it gets nowhere.
            Vector3 best = middle;
            float farthest = 0f;
            for (int index = 0; index <= STEEPER_PITCHES.Length; index++)
            {
                float pitch = index == 0 ? numbers.Pitch : STEEPER_PITCHES[index - 1];
                foreach (float beside in YAWS_BESIDE)
                {
                    Vector3 place = middle + numbers.Distance * ViewMath.DirectionOf(pitch, yaw + beside);
                    Meeting meeting = box.Move(middle, place, numbers.IsStoppedByPeople);
                    if (!meeting.IsStopped)
                    {
                        return place;
                    }

                    if (meeting.Share > farthest)
                    {
                        farthest = meeting.Share;
                        best = meeting.Place + OFF_WALL * meeting.Normal;
                    }
                }
            }

            return best;
        }

        private Vector3 DrawnPlaceOf(Entity entity) =>
            Vector3.Lerp(entity.PlaceBefore, entity.PlaceNext, clock.Share);

        private float DrawnYawOf(Entity entity) =>
            ViewMath.Between(entity.AnglesBefore.Y, entity.AnglesNext.Y, clock.Share);
    }
}
