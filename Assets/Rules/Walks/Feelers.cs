using System;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>What somebody notices around him before he makes a step: people ahead, and walls.</summary>
    internal sealed class Feelers
    {
        // He looks out for others this far ahead, with a box so much wider than his.
        private const float VIEW = 64f;
        private const float WIDER = 8f;

        // Lower than this he steps over things, and does not mind what is only as much below his highest.
        private const float LEAST_HEIGHT = 18f;

        // How far he feels for walls, in half widths of his box: on the way to his goal, and along another wall.
        private const float AHEAD = 2.5f;
        private const float ASIDE = 5f / 3f;

        // While others are ahead of him he feels for a side to go along: to his left and right so many half widths, and
        // ahead so many times as far. The angle to the left and right begins with this, is so much larger in each tick,
        // and begins again after so many.
        private const float SIDEWAYS = 1.66f;
        private const float FARTHER_AHEAD = 1.5f;
        private const float FIRST_ANGLE = 45f;
        private const float SWING = 5f;
        private const int SWINGS = 18;

        // What faces up more than this is a floor, and what faces so little to a side stops nobody.
        private const float FLOOR = 0.6f;
        private const float FLAT = 0.1f;

        // A wall that he goes along may seem to look against him by a rounding, but by no more than this.
        private const float AGAINST = 0.1f;

        // He turns back only when nothing ends his way back for so far: he would go to and fro between two walls.
        private const float OPEN = 200f;

        // What makes him stand higher by less than this is no stair, and he looks no farther than up so many.
        private const float LEAST_STAIR = 1f;
        private const int MOST_STAIRS = 8;

        private readonly ISpace space;
        private readonly Footing footing;
        private readonly Gaps gaps;

        public Feelers(ISpace space, Footing footing)
        {
            this.space = space;
            this.footing = footing;
            gaps = new Gaps(space);
        }

        /// <summary>Whether somebody is ahead of him, or right beside him.</summary>
        public bool SeesSomebody(Entity who, Vector2 facing)
        {
            var wider = new Vector3(WIDER, WIDER, 0f);
            Vector3 lowest = Low(who) - wider;
            Vector3 highest = who.Highest + wider;
            highest.Z = Math.Max(who.Highest.Z - LEAST_HEIGHT, lowest.Z);
            Meeting meeting = space.Move(
                who.Place, who.Place + new Vector3(facing * VIEW, 0f), lowest, highest, Barriers.OthersThan(who));
            return meeting.IsStopped || meeting.BeginsInside;
        }

        /// <summary>How far he feels for a side to go along, to the left and to the right.</summary>
        public static float SidewaysOf(Entity who) => MathF.Floor(who.Highest.Y * SIDEWAYS);

        /// <summary>
        /// Looks for the nearest side of a wall or of anybody, ahead of him and beside him; null when none of it is a
        /// wall, and when he is in something.
        /// </summary>
        /// <param name="tick">Says how far to the sides he feels in it.</param>
        public Meeting? FindSide(Entity who, Vector2 facing, long tick)
        {
            // To the sides it is as far as a square reaches there.
            float sideways = SidewaysOf(who);
            float angle = FIRST_ANGLE + tick % SWINGS * SWING;
            Vector2 slant = Vector2.Abs(Yaws.DirectionOf(angle));
            float aslant = sideways / Math.Max(slant.X, slant.Y);
            Span<Vector2> ways = stackalloc Vector2[]
            {
                Yaws.Turned(facing, -angle) * aslant, Yaws.Turned(facing, angle) * aslant,
                facing * (sideways * FARTHER_AHEAD),
            };

            Meeting? nearest = null;
            bool isAtWall = false;
            foreach (Vector2 way in ways)
            {
                Meeting meeting = Move(who, who.Place, way, Barriers.For(who));
                if (meeting.BeginsInside)
                {
                    return null;
                }

                if (meeting.IsStopped && meeting.Normal.Z <= FLOOR)
                {
                    isAtWall |= Barriers.IsStill(meeting);
                    nearest = nearest == null || meeting.Share < nearest.Value.Share ? meeting : nearest;
                }
            }

            return isAtWall ? nearest : null;
        }

        /// <summary>Looks for the wall that keeps him from going straight to his goal; null for none.</summary>
        /// <param name="direction">The way to the goal, of length 1.</param>
        /// <param name="turning">How far ahead he has to look, as he cannot turn aside in less.</param>
        public Wall? FindBetween(Entity who, Vector2 direction, Vector3 goal, float turning)
        {
            float length = Math.Max(who.Highest.Y * AHEAD, turning);
            float gone = 0f;
            Vector3 place = who.Place;
            for (int stair = 0; stair < MOST_STAIRS; stair++)
            {
                Meeting meeting = Feel(who, place, direction * (length - gone));
                var there = new Vector3(goal.X, goal.Y, place.Z);
                if (!IsWall(meeting) || Vector3.Dot(meeting.Normal, place) <= meeting.Distance
                    || Vector3.Dot(meeting.Normal, there) >= meeting.Distance)
                {
                    return null;
                }

                // It may be the next stair but one: then he would stand higher when he comes to it.
                gone += Vector2.Distance(Yaws.Ground(place), Yaws.Ground(meeting.Place));
                place = footing.Under(who, meeting.Place, Barriers.WallsFor(who));
                if (place.Z < meeting.Place.Z + LEAST_STAIR)
                {
                    Vector2 away = Vector2.Normalize(Yaws.Ground(meeting.Normal));
                    return new Wall(away, gone, gaps.FindBeside(who, direction, meeting));
                }
            }

            return null;
        }

        /// <summary>Looks for another wall that ends his way along one; null for none.</summary>
        public Wall? FindEnd(Entity who, Vector2 along) => FindAgainst(who, along, who.Highest.Y * ASIDE);

        /// <summary>Whether nothing ends his way for so far that it is worth to turn back.</summary>
        public bool IsOpen(Entity who, Vector2 along) => FindAgainst(who, along, OPEN) == null;

        /// <summary>
        /// Whether a place is in a wall, or in a thing that he cannot step over, as high as he stands now.
        /// </summary>
        public bool IsInWall(Entity who, Vector3 place)
        {
            var foot = new Vector3(0f, 0f, Low(who).Z);
            var head = new Vector3(0f, 0f, who.Highest.Z);
            var there = new Vector3(place.X, place.Y, who.Place.Z);
            return space.Move(there, there, foot, head, Barriers.WallsFor(who)).BeginsInside;
        }

        private Wall? FindAgainst(Entity who, Vector2 along, float length)
        {
            Meeting meeting = Feel(who, who.Place, along * length);
            if (!IsWall(meeting) || Vector2.Dot(Yaws.Ground(meeting.Normal), along) >= -AGAINST)
            {
                return null;
            }

            float distance = Vector2.Distance(Yaws.Ground(who.Place), Yaws.Ground(meeting.Place));
            return new Wall(
                Vector2.Normalize(Yaws.Ground(meeting.Normal)), distance, gaps.FindBeside(who, along, meeting));
        }

        private Meeting Feel(Entity who, Vector3 place, Vector2 way) =>
            Move(who, place, way, Barriers.WallsFor(who));

        private Meeting Move(Entity who, Vector3 place, Vector2 way, in Obstacles obstacles) =>
            space.Move(place, place + new Vector3(way, 0f), Low(who), who.Highest, obstacles);

        /// <summary>The lowest corner of what he feels with: he steps over what is lower.</summary>
        public static Vector3 Low(Entity who) =>
            new Vector3(who.Lowest.X, who.Lowest.Y, Math.Min(who.Lowest.Z + LEAST_HEIGHT, who.Highest.Z));

        /// <summary>Whether it is a wall that he has met, and no floor.</summary>
        public static bool IsWall(in Meeting meeting) =>
            meeting.IsStopped && meeting.Normal.Z <= FLOOR && Yaws.Ground(meeting.Normal).Length() >= FLAT;
    }
}
