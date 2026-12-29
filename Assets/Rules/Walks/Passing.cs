using System;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>
    /// Which step somebody makes who has others ahead of him: to his right, and along the nearest side of a wall or of
    /// somebody. While his steps are refused he bears to his right more and more.
    /// </summary>
    internal sealed class Passing
    {
        // How much more he bears to his right in each tick. He bears aside by no more than so many times as much as a
        // step of his can change.
        private const float VEER = 1f;
        private const float MOST = 2f;

        // How much he bears away from a side that is as far off as he feels for one. From a nearer one it is less.
        private const float AWAY = 2f;

        // How far off a side is, is told in tenths of a unit.
        private const float TENTHS = 10f;

        private readonly Feelers feelers;

        public Passing(Feelers feelers)
        {
            this.feelers = feelers;
        }

        /// <param name="step">His last step; nothing when he begins from rest.</param>
        /// <param name="direction">The way to his goal, of length 1.</param>
        /// <param name="notes">Keep how much he bears aside.</param>
        /// <param name="tick">The one in which he makes the step.</param>
        public Vector2 Next(
            Entity who, Vector2 step, Vector2 direction, in Goal goal, Notes notes, long tick)
        {
            Pace pace = Pace.Of(who, goal.IsRunning);
            Vector2 facing = Yaws.DirectionOf(who.Angles.Y);
            Vector2 right = Yaws.RightOf(facing);

            // After a refused step he feels for no side, and bears on as he did.
            Meeting? side = who.Walk.Refused > 0 ? null : feelers.FindSide(who, facing, tick);
            if (side != null)
            {
                if (!IsBetween(side.Value, who.Place, goal.Place))
                {
                    // It leaves him no room to go by, or no need to.
                    return pace.Steer(step, direction);
                }

                notes.Aside = Along(side.Value, who, facing, pace);
            }

            Vector2 aside = notes.Aside + right * VEER;
            float most = pace.Change * MOST;
            float length = aside.Length();
            notes.Aside = length > most ? aside * (most / length) : aside;
            return pace.Bound(step + notes.Aside, right);
        }

        private static Vector2 Along(in Meeting side, Entity who, Vector2 facing, Pace pace)
        {
            Vector2 away = AwayFrom(side);
            Vector2 along = Yaws.RightOf(away);
            along *= Vector2.Dot(along, facing) < 0f ? -pace.Change : pace.Change;
            float distance = MathF.Floor(MathF.Abs(Beyond(side, who.Place)) * TENTHS) / TENTHS;
            float farthest = Feelers.SidewaysOf(who);
            return distance < farthest ? along + away * (AWAY * distance / farthest) : along;
        }

        // Whether a goal is not on the same side of it as he is.
        private static bool IsBetween(in Meeting side, Vector3 place, Vector3 goal) =>
            !(Beyond(side, goal) * Beyond(side, place) > 0f);

        // How far a place is in front of it; below 0 behind it.
        private static float Beyond(in Meeting side, Vector3 place) =>
            Vector2.Dot(AwayFrom(side), Yaws.Ground(place)) - side.Distance;

        // Over the ground and of length 1; nothing for a ceiling.
        private static Vector2 AwayFrom(in Meeting side)
        {
            Vector2 away = Yaws.Ground(side.Normal);
            float length = away.Length();
            return length > 0f ? away / length : Vector2.Zero;
        }
    }
}
