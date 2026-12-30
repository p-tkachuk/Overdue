using System.Numerics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>
    /// Takes somebody on towards a goal, a step in each tick, as people go in the streets: round others and along
    /// walls, over the ground and through doors.
    /// </summary>
    internal sealed class Walking
    {
        // After so many refused steps in a row he is put to his goal.
        private const int PATIENCE = 12;

        private readonly Level level;
        private readonly Notebook notebook;
        private readonly Course course;
        private readonly Footing footing;
        private readonly Legs legs;
        private readonly Doors doors;
        private readonly Rescue rescue;

        public Walking(
            Level level, Notebook notebook, Course course, Footing footing, Legs legs, Doors doors, Rescue rescue)
        {
            this.level = level;
            this.notebook = notebook;
            this.course = course;
            this.footing = footing;
            this.legs = legs;
            this.doors = doors;
            this.rescue = rescue;
        }

        /// <summary>His step in this tick. Anything can have happened to him after that.</summary>
        /// <param name="step">His last step; nothing when he begins from rest.</param>
        /// <returns>Whether he was held up: somebody was in his way, or his step was refused.</returns>
        public bool Go(Entity who, Vector2 step, in Goal goal)
        {
            notebook.Of(who).WentIn = level.Ticks;
            if (goal.IsStraight)
            {
                GoStraight(who, step, goal);
                return false;
            }

            WalkState walk = who.Walk;
            Vector2 next = course.Next(who, step, goal, notebook.Of(who), level.Ticks, out Hindrance met);
            if (GoesToAndFro(who, met) && TryPutAt(who, goal))
            {
                walk.Refused = 0;
                return false;
            }

            Foothold hold = legs.Step(who, next, Yaws.Of(next), Barriers.For(who));
            if (hold.IsThere)
            {
                Took(who, next);
            }
            else if (!doors.TryUseShut(who, hold.Door))
            {
                walk.Refused++;
                if (walk.Refused % PATIENCE == 0 && TryPutAt(who, goal))
                {
                    walk.Refused = 0;
                }

                return true;
            }

            return met == Hindrance.Somebody;
        }

        /// <summary>
        /// Puts one who does not get on to his goal, or beside it. To somebody he is put just where they are.
        /// </summary>
        /// <returns>Whether there was room for him; otherwise he is where he was.</returns>
        public bool TryPutAt(Entity who, in Goal goal)
        {
            if (goal.Whom == null)
            {
                return notebook.Of(who).IsThere = rescue.TryPutAt(who, goal.Place);
            }

            who.PutAt(goal.Place, who.Angles);
            return true;
        }

        private void GoStraight(Entity who, Vector2 step, in Goal goal)
        {
            Vector2 next = Course.Straight(who, step, goal);
            Vector3 place = footing.Through(who, next, Barriers.ForStraight(who));
            who.MoveTo(place, new Vector3(who.Angles.X, Yaws.Of(next), who.Angles.Z));
            Took(who, next);
        }

        private void Took(Entity who, Vector2 step)
        {
            who.Walk.Refused = 0;
            who.Velocity = Legs.VelocityOf(step);
            legs.Touch(who);
        }

        // Whether he does so between walls alone, and would do it for good.
        private bool GoesToAndFro(Entity who, Hindrance met)
        {
            Trail trail = notebook.Of(who).Trail;

            // Where he goes round somebody does not count here, but as a delay. What he has noticed before stays, as he
            // may meet them again and again.
            if (met == Hindrance.Somebody || (met == Hindrance.None && trail.IsEmpty) || !trail.Follow(who.Place))
            {
                return false;
            }

            trail.Forget();
            return true;
        }
    }
}
