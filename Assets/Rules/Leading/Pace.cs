using System;
using System.Numerics;

namespace Overdue.Leading
{
    /// <summary>
    /// What becomes of his speed: he pushes, the ground slows him, the earth pulls, and what he is up against pushes
    /// back. Time is cut into moments, and for each the speed is found with which it ends if all of these are at work
    /// on that speed at once.
    /// </summary>
    internal static class Pace
    {
        /// <summary>Who goes up faster than this is not on the ground, whatever is under him.</summary>
        public const float LIFTS_OFF = 100f;

        /// <summary>
        /// Who pushes and is slower than this is held by the ground only in proportion to his speed. So a push that is
        /// too weak for it makes him creep.
        /// </summary>
        public const float CREEPS = 10f;

        // The longest moment, in seconds. Shorter ones change nothing that can be seen.
        private const float MOMENT = 0.002f;

        // What he gains in a second by pushing, as a share of the speed he wants.
        private const float PUSH_ON_GROUND = 10f;
        private const float PUSH_IN_AIR = 1f;

        // What the ground takes in a second: a share of the speed, but at least so much.
        private const float GROUND_SHARE = 6f;
        private const float GROUND_LEAST = 600f;

        private const float FALL = 800f;

        // Who is slower and does not push stands.
        private const float STANDS = 1f;

        // What a wall takes of the speed along it, as a share of how hard it pushes back.
        private const float WALL_SHARE = 0.5f;

        // A wall takes less from who hardly moves: less than half of that share from who is slower than what his push
        // into it would give him in so many seconds.
        private const float WALL_GRIP = 0.02f;

        /// <summary>His speed after a while on the ground.</summary>
        /// <param name="way">How far he has come by then, if nothing else gets in the way.</param>
        public static Vector3 OnGround(
            Vector3 speed, in Push push, float seconds, Contacts contacts, out Vector3 way) =>
            Pass(speed, push, seconds, contacts, true, out way);

        /// <summary>The same in the air.</summary>
        public static Vector3 InAir(Vector3 speed, in Push push, float seconds, Contacts contacts, out Vector3 way) =>
            Pass(speed, push, seconds, contacts, false, out way);

        /// <summary>
        /// His speed after he has run into the last of the surfaces. What goes straight into it is lost, and along it
        /// half the sine of the angle at which he came.
        /// </summary>
        public static Vector3 RunInto(Vector3 speed, Contacts contacts)
        {
            Vector3 left = contacts.Leave(speed, out float back);
            return back > 0f ? left * (1f - WALL_SHARE * back / speed.Length()) : left;
        }

        private static Vector3 Pass(
            Vector3 speed, in Push push, float seconds, Contacts contacts, bool isOnGround, out Vector3 way)
        {
            way = Vector3.Zero;
            int moments = (int)MathF.Ceiling(seconds / MOMENT);
            float moment = seconds / Math.Max(1, moments);
            for (int index = 0; index < moments; index++)
            {
                Vector3 next = AfterMoment(speed, push, moment, contacts, isOnGround);
                way += (speed + next) * (moment / 2f);
                speed = next;
            }

            way = contacts.KeepOff(way);
            return speed;
        }

        private static Vector3 AfterMoment(
            Vector3 speed, in Push push, float moment, Contacts contacts, bool isOnGround)
        {
            if (!isOnGround)
            {
                speed.Z -= FALL * moment;
            }

            Vector3 without = Slow(speed, push, moment, contacts, isOnGround);
            if (push.IsNone)
            {
                return isOnGround && without.Length() < STANDS ? Vector3.Zero : without;
            }

            // He pushes as hard as he can, but no harder than it takes to go as fast as he wants, that way.
            float strength = (isOnGround ? PUSH_ON_GROUND : PUSH_IN_AIR) * push.Speed;
            Vector3 with = Slow(speed + push.Way * (strength * moment), push, moment, contacts, isOnGround);
            float slowest = Vector3.Dot(without, push.Way);
            float fastest = Vector3.Dot(with, push.Way);
            if (fastest <= push.Speed)
            {
                return with;
            }

            return slowest >= push.Speed
                ? without
                : Vector3.Lerp(without, with, (push.Speed - slowest) / (fastest - slowest));
        }

        // What walls and the ground leave of a speed.
        private static Vector3 Slow(
            Vector3 speed, in Push push, float moment, Contacts contacts, bool isOnGround)
        {
            Vector3 left = contacts.Leave(speed, out float back);
            float length = left.Length();
            if (length == 0f)
            {
                return Vector3.Zero;
            }

            float kept = length;
            if (back > 0f)
            {
                float gentle = back / moment * WALL_GRIP;
                kept -= WALL_SHARE * back * length / MathF.Sqrt(length * length + gentle * gentle);
            }

            if (isOnGround)
            {
                float creeping = push.IsNone ? 0f : kept / (1f + GROUND_LEAST / CREEPS * moment);
                float held = MathF.Max(kept - GROUND_LEAST * moment, creeping);
                kept = MathF.Min(kept / (1f + GROUND_SHARE * moment), held);
            }

            return left * (MathF.Max(0f, kept) / length);
        }
    }
}
