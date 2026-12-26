using System;
using System.Numerics;

namespace Overdue.Talks
{
    /// <summary>
    /// How the view goes to its place and turns to what it looks at, in steps that are the same however long a frame
    /// is. A forerunner goes before it, so that it sets out slowly for a place nearby.
    /// </summary>
    internal sealed class ViewGlide
    {
        // The highest speed counts for so many steps.
        private const float STEPS = 20f;

        private const float SHARE_OF_FORERUNNER = 0.2f;

        // Of the distance at which the view stands off: beyond that the forerunner does not go, but is there.
        private const float LEAPS_BEYOND = 2f;

        // As near to the forerunner as that the view stays.
        private const float NEAR = 0.1f;

        // A lag up to the first of these counts by itself, a higher one by one of the other two.
        private const float LOW_LAG = 10f;
        private const float LAG_FOR_SPEED = 100f;
        private const float LAG_FOR_TURN = 1000f;

        private readonly ViewWay way;

        // Null before the first step of a level.
        private Vector3? forerunner;

        // The angles with which it would look right at the point, from where it stood in the last step.
        private Vector3 look;

        public ViewGlide(ViewWay way)
        {
            this.way = way;
        }

        /// <summary>Where it stands now.</summary>
        public Vector3 Place => way.Place;

        /// <summary>How it is turned now: pitch, yaw and no roll.</summary>
        public Vector3 Angles { get; private set; }

        /// <summary>Begins somewhere, with nowhere to go. The forerunner stays where it was.</summary>
        public void Begin(Vector3 place, Vector3 angles)
        {
            way.PutAt(place);
            Angles = new Vector3(angles.X, angles.Y, 0f);
        }

        /// <param name="place">Where it is to stand.</param>
        /// <param name="point">What it looks at.</param>
        public void Step(Vector3 place, Vector3 point, ViewNumbers numbers)
        {
            way.LeadTo(place, numbers.IsStoppedByPeople);
            Vector3 ahead = Follow(place, numbers.Distance);
            forerunner = ahead;
            float distance = Vector3.Distance(way.Place, ahead);
            bool isLow = numbers.Lag <= LOW_LAG;
            if (distance > NEAR)
            {
                float speed = distance * numbers.Lag / (isLow ? LOW_LAG : LAG_FOR_SPEED);
                way.Go(Math.Min(speed, numbers.Speed) / STEPS);
            }

            Vector3 direction = point - way.Place;
            look = new Vector3(ViewMath.PitchOf(direction), ViewMath.YawOf(direction), 0f);
            float share = Math.Min(numbers.Lag / (isLow ? LOW_LAG : LAG_FOR_TURN), 1f);
            Angles = new Vector3(
                ViewMath.Between(Angles.X, look.X, share), ViewMath.Between(Angles.Y, look.Y, share), 0f);
        }

        /// <summary>
        /// Leaves out the rest of the way, right after a step: it stands where the forerunner is, and is turned as if
        /// it still looked from where it came to in that step.
        /// </summary>
        public void Arrive()
        {
            if (forerunner is Vector3 ahead)
            {
                Begin(ahead, look);
            }
        }

        // Where the forerunner is after this step.
        private Vector3 Follow(Vector3 place, float standsOff)
        {
            bool isNear = forerunner is Vector3 before && Vector3.Distance(before, place) <= LEAPS_BEYOND * standsOff;
            return isNear ? Vector3.Lerp(forerunner.Value, place, SHARE_OF_FORERUNNER) : place;
        }
    }
}
