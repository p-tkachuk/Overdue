using System;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>
    /// Finds out whether a wall that somebody would run against ends beside him, as at a doorway or the corner of a
    /// house. He tries it with two poles as high as he is, one near each side of his box.
    /// </summary>
    internal sealed class Gaps
    {
        // The poles stand so far within the sides of his box.
        private const float WITHIN = 1f;

        // They go so far behind the face of the wall, and stay when it is farther to there than the second number.
        private const float BEHIND = 64f;
        private const float FARTHEST = 200f;

        // How wide the gap is he feels so far behind the face, and he does not go into one that is not wider than his
        // box by this.
        private const float INSIDE = 2f;
        private const float SPARE = 0.5f;

        private readonly ISpace space;

        public Gaps(ISpace space)
        {
            this.space = space;
        }

        /// <summary>
        /// The way along the wall to where he gets through, of any length; null when there is no such place within
        /// the width of his box.
        /// </summary>
        /// <param name="direction">The way on which he would meet the wall, of length 1.</param>
        public Vector2? FindBeside(Entity who, Vector2 direction, in Meeting wall)
        {
            Vector2 right = Yaws.RightOf(direction);
            Vector2 side = right * ((who.Highest.Y - WITHIN) * WidthAcross(right));
            Vector2 toRight = side + WayToFace(who, side, direction, wall);
            Vector2 toLeft = -side + WayToFace(who, -side, direction, wall);
            if (Math.Max((toRight - side).Length(), (toLeft + side).Length()) > FARTHEST)
            {
                return null;
            }

            bool isRightFree = IsFree(who, side, toRight + direction * BEHIND);
            if (isRightFree == IsFree(who, -side, toLeft + direction * BEHIND))
            {
                return null;
            }

            Vector2 way = isRightFree ? toRight - toLeft : toLeft - toRight;
            Vector2 inside = (isRightFree ? toRight : toLeft) + direction * INSIDE;
            return HasRoom(who, inside, Vector2.Normalize(way)) ? way : (Vector2?)null;
        }

        // How a place beside his middle comes to the face of a wall in a direction, however far it goes on.
        private static Vector2 WayToFace(Entity who, Vector2 beside, Vector2 direction, in Meeting wall)
        {
            float left = wall.Distance - Vector3.Dot(wall.Normal, who.Place + new Vector3(beside, 0f));
            return direction * (left / Vector3.Dot(wall.Normal, new Vector3(direction, 0f)));
        }

        // Whether his box fits through the gap in which a pole stands.
        private bool HasRoom(Entity who, Vector2 inside, Vector2 along)
        {
            float needed = 2f * who.Highest.Y * WidthAcross(along) + SPARE;
            float room = Reach(who, inside, inside + along * needed);
            return room >= needed || room + Reach(who, inside, inside - along * needed) >= needed;
        }

        // By how much a box is wider than along its sides when one looks at it aslant.
        private static float WidthAcross(Vector2 direction) => Math.Abs(direction.X) + Math.Abs(direction.Y);

        // Whether a pole gets from one place beside his middle to another.
        private bool IsFree(Entity who, Vector2 from, Vector2 to) => !Feelers.IsWall(Move(who, from, to));

        // How far a pole gets on such a way.
        private float Reach(Entity who, Vector2 from, Vector2 to)
        {
            Meeting meeting = Move(who, from, to);
            Vector2 end = Feelers.IsWall(meeting) ? Yaws.Ground(meeting.Place - who.Place) : to;
            return Vector2.Distance(from, end);
        }

        private Meeting Move(Entity who, Vector2 from, Vector2 to)
        {
            var foot = new Vector3(0f, 0f, Feelers.Low(who).Z);
            var head = new Vector3(0f, 0f, who.Highest.Z);
            return space.Move(
                who.Place + new Vector3(from, 0f), who.Place + new Vector3(to, 0f), foot, head,
                Barriers.WallsFor(who));
        }
    }
}
