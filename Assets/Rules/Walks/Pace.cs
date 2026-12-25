using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>
    /// How somebody's step can change from one tick to the next. A step is where he goes in a tick, over the ground.
    /// </summary>
    internal readonly struct Pace
    {
        // The speed of one who has no kind, or one without a speed.
        private const float DEFAULT_SPEED = 8f;

        private const float RUNNING_SPEED = 24f;
        private const float RUNNING_CHANGE = 15.4f;

        // One who goes no faster changes his step to any other at once: at most from there to straight back.
        private const float SLOW = 1f;

        // One whose goal lies straight behind him has nothing that says to which side to turn. He goes as if it lay
        // this far beside the line.
        private const float ASIDE = 20f;

        // By how much a step can change, for some speeds. Between two of them it is evenly between.
        private static readonly (float Speed, float Change)[] CHANGES =
        {
            (SLOW, 2f), (5f, 3.1f), (6f, 3.3f), (7f, 3.6f), (8f, 3.8f), (32f, 9.2f),
        };

        private Pace(float longest, float shortest, float change)
        {
            Longest = longest;
            Shortest = shortest;
            Change = change;
        }

        /// <summary>His speed, and so the length that his step comes to.</summary>
        public float Longest { get; }

        public float Shortest { get; }

        /// <summary>By how much his step can change in a tick.</summary>
        public float Change { get; }

        /// <summary>
        /// How far he has to look ahead: about so far he still goes that way while he turns aside, with the step in
        /// which he comes to see why.
        /// </summary>
        public float Turning => Longest * Longest / Change + Longest;

        public static Pace Of(Entity who, bool isRunning)
        {
            float speed = who.Kind != null && who.Kind.Speed > 0f ? who.Kind.Speed : DEFAULT_SPEED;
            return isRunning
                ? new Pace(RUNNING_SPEED, RUNNING_SPEED, RUNNING_CHANGE)
                : new Pace(speed, speed / 2f, ChangeAt(speed));
        }

        /// <summary>His next step when he wants to go in a direction.</summary>
        public Vector2 Steer(Vector2 step, Vector2 direction)
        {
            Vector2 change = Aside(step, direction) * Longest - step;
            float length = change.Length();
            return Bound(length > Change ? step + change * (Change / length) : step + change, direction);
        }

        /// <summary>A step that is as long as one of his can be.</summary>
        /// <param name="direction">Where a step goes that would have no direction.</param>
        public Vector2 Bound(Vector2 step, Vector2 direction)
        {
            float length = step.Length();
            if (!(length > 0f))
            {
                return direction * Shortest;
            }

            return step * (Math.Clamp(length, Shortest, Longest) / length);
        }

        private static float ChangeAt(float speed)
        {
            if (speed <= SLOW)
            {
                return 2f * speed;
            }

            int above = 1;
            while (above < CHANGES.Length - 1 && speed > CHANGES[above].Speed)
            {
                above++;
            }

            (float Speed, float Change) low = CHANGES[above - 1];
            (float Speed, float Change) high = CHANGES[above];
            return low.Change + (high.Change - low.Change) * (speed - low.Speed) / (high.Speed - low.Speed);
        }

        // The direction itself, unless it is nearly straight back.
        private static Vector2 Aside(Vector2 step, Vector2 direction)
        {
            float length = step.Length();
            if (!(length > 0f))
            {
                return direction;
            }

            Vector2 back = -step / length;
            Vector2 aside = Yaws.Turned(back, ASIDE);
            if (Vector2.Dot(direction, back) <= Vector2.Dot(aside, back))
            {
                return direction;
            }

            return Vector2.Dot(direction, Yaws.RightOf(back)) > 0f ? Yaws.Turned(back, -ASIDE) : aside;
        }
    }
}
