using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>
    /// Which step somebody wants to make next: to his goal, past others and along walls. Whether he can make it is
    /// not asked here.
    /// </summary>
    internal sealed class Course
    {
        // Along a wall he keeps off a little: nearer than this he goes away from it. His step changes away from it by
        // no more than the second number in a tick.
        private const float KEPT_OFF = 6f;
        private const float MOST_AWAY = 2f;

        // Who turns round beside a wall goes away from it meanwhile, by such a share of his way.
        private const float AWAY_TO_TURN = 0.5f;

        // Before a wall he has to be nearer to his goal by this than its reach asks for, so that no rounding keeps him
        // standing there.
        private const float SURELY = 1f;

        // After a refused step he tries this many degrees to either side of the way to his goal too.
        private static readonly float[] TRIES = { 0f, 20f, -20f };

        private readonly Feelers feelers;
        private readonly Passing passing;

        public Course(Feelers feelers)
        {
            this.feelers = feelers;
            passing = new Passing(feelers);
        }

        /// <summary>The next step of one whom nothing turns aside.</summary>
        /// <param name="step">His last step; nothing when he begins from rest.</param>
        public static Vector2 Straight(Entity who, Vector2 step, in Goal goal) =>
            Pace.Of(who, goal.IsRunning).Steer(step, DirectionTo(who, goal));

        /// <param name="step">His last step; nothing when he begins from rest.</param>
        /// <param name="tick">The one in which he makes the step.</param>
        /// <param name="met">What he goes by, if it is not his goal alone.</param>
        public Vector2 Next(Entity who, Vector2 step, in Goal goal, Notes notes, long tick, out Hindrance met)
        {
            Pace pace = Pace.Of(who, goal.IsRunning);
            Vector2 facing = Yaws.DirectionOf(who.Angles.Y);
            Vector2 direction = DirectionTo(who, goal);
            int refused = who.Walk.Refused;
            notes.Aside = refused > 0 ? notes.Aside : Vector2.Zero;
            if (!who.Walk.PassesOthers && feelers.SeesSomebody(who, facing))
            {
                met = Hindrance.Somebody;
                return passing.Next(who, step, direction, goal, notes, tick);
            }

            // After a refused step he feels for no wall.
            met = Hindrance.None;
            if (refused > 0)
            {
                return pace.Steer(step, Yaws.Turned(direction, TRIES[refused % TRIES.Length]));
            }

            Wall? wall = feelers.FindBetween(who, direction, goal.Place, pace.Turning);
            if (wall == null)
            {
                return pace.Steer(step, direction);
            }

            if (IsThereBefore(who, wall.Value, goal))
            {
                return UpTo(wall.Value, pace.Steer(step, direction), direction);
            }

            met = Hindrance.Wall;
            return Along(who, pace, step, facing, wall.Value);
        }

        // Whether he has come to his goal when he stands at the wall, as to one that lies in a thing: to go along it
        // would take him away from there. To one that lies behind it, as behind a thin fence, he goes round.
        private bool IsThereBefore(Entity who, in Wall wall, in Goal goal) =>
            wall.Opening == null
            && Vector2.Distance(Yaws.Ground(who.Place), Yaws.Ground(goal.Place)) - wall.Distance < goal.Reach - SURELY
            && feelers.IsInWall(who, goal.Place);

        // The step, or a shorter one straight on when he would be in the wall after it.
        private static Vector2 UpTo(in Wall wall, Vector2 step, Vector2 direction) =>
            step.Length() > wall.Distance ? direction * wall.Distance : step;

        // Right at his goal he goes on as he faces.
        private static Vector2 DirectionTo(Entity who, in Goal goal)
        {
            Vector2 direction = Yaws.Between(who.Place, goal.Place);
            return direction == Vector2.Zero ? Yaws.DirectionOf(who.Angles.Y) : direction;
        }

        private Vector2 Along(Entity who, Pace pace, Vector2 step, Vector2 facing, in Wall wall)
        {
            Vector2 along = Yaws.RightOf(wall.Away);
            along *= Vector2.Dot(along, wall.Opening ?? facing) < 0f ? -1f : 1f;
            Wall? end = wall.Opening == null ? feelers.FindEnd(who, along) : null;
            if (end?.Opening != null)
            {
                return pace.Steer(step, Vector2.Normalize(end.Value.Opening.Value));
            }

            if (end != null && feelers.IsOpen(who, -along))
            {
                along = -along;
            }

            if (Vector2.Dot(step, along) < 0f)
            {
                // Who turns round does it away from the wall.
                return pace.Steer(step, Vector2.Normalize(along + wall.Away * AWAY_TO_TURN));
            }

            float wanted = wall.Distance < KEPT_OFF ? 1f : 0f;
            float away = Math.Clamp(wanted - Vector2.Dot(step, wall.Away), 0f, MOST_AWAY);
            return pace.Bound(step + along * pace.Change + wall.Away * away, along);
        }
    }
}
