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
        // How much his step changes to the right in a tick while somebody is ahead.
        private const float VEER = 1f;

        // Along a wall he keeps off a little: nearer than this he goes away from it. His step changes away from it by
        // no more than the second number in a tick.
        private const float KEPT_OFF = 6f;
        private const float MOST_AWAY = 2f;

        // Who turns round beside a wall goes away from it meanwhile, by such a share of his way.
        private const float AWAY_TO_TURN = 0.5f;

        // After a refused step he tries this many degrees to either side of the way to his goal too.
        private static readonly float[] TRIES = { 0f, 20f, -20f };

        private readonly Feelers feelers;

        public Course(Feelers feelers)
        {
            this.feelers = feelers;
        }

        /// <summary>The next step of one whom nothing turns aside.</summary>
        /// <param name="step">His last step; nothing when he begins from rest.</param>
        public static Vector2 Straight(Entity who, Vector2 step, in Goal goal) =>
            Pace.Of(who, goal.IsRunning).Steer(step, DirectionTo(who, goal));

        /// <param name="step">His last step; nothing when he begins from rest.</param>
        /// <param name="met">What he goes by, if it is not his goal alone.</param>
        public Vector2 Next(Entity who, Vector2 step, in Goal goal, out Hindrance met)
        {
            Pace pace = Pace.Of(who, goal.IsRunning);
            Vector2 facing = Yaws.DirectionOf(who.Angles.Y);
            Vector2 direction = DirectionTo(who, goal);

            // After a refused step he feels for no wall.
            int refused = who.Walk.Refused;
            met = !who.Walk.PassesOthers && feelers.SeesSomebody(who, facing)
                ? Hindrance.Somebody
                : Hindrance.None;
            if (met == Hindrance.Somebody && (refused > 0 || !feelers.FeelsWall(who, facing)))
            {
                met = Hindrance.SomebodyToPass;
                Vector2 right = Yaws.RightOf(facing);
                return pace.Bound(step + right * VEER, right);
            }

            if (refused > 0)
            {
                return pace.Steer(step, Yaws.Turned(direction, TRIES[refused % TRIES.Length]));
            }

            Wall? wall = feelers.FindBetween(who, direction, goal.Place, pace.Turning);
            if (wall == null)
            {
                return pace.Steer(step, direction);
            }

            met = met == Hindrance.None ? Hindrance.Wall : met;
            return Along(who, pace, step, facing, wall.Value);
        }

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
