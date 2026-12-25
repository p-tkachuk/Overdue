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

        // How far he feels for walls, in half widths of his box: ahead, and at some degrees to both sides.
        private const float AHEAD = 2.5f;
        private const float ASIDE = 5f / 3f;
        private const float DEGREES_ASIDE = 45f;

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

        /// <summary>Whether he feels a wall ahead of him or to one of his sides.</summary>
        public bool FeelsWall(Entity who, Vector2 facing)
        {
            float halfWidth = who.Highest.Y;
            return IsWall(Feel(who, who.Place, facing * (halfWidth * AHEAD)))
                || IsWall(Feel(who, who.Place, Yaws.Turned(facing, DEGREES_ASIDE) * (halfWidth * ASIDE)))
                || IsWall(Feel(who, who.Place, Yaws.Turned(facing, -DEGREES_ASIDE) * (halfWidth * ASIDE)));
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
            space.Move(place, place + new Vector3(way, 0f), Low(who), who.Highest, Barriers.WallsFor(who));

        /// <summary>The lowest corner of what he feels with: he steps over what is lower.</summary>
        public static Vector3 Low(Entity who) =>
            new Vector3(who.Lowest.X, who.Lowest.Y, Math.Min(who.Lowest.Z + LEAST_HEIGHT, who.Highest.Z));

        /// <summary>Whether it is a wall that he has met, and no floor.</summary>
        public static bool IsWall(in Meeting meeting) =>
            meeting.IsStopped && meeting.Normal.Z <= FLOOR && Yaws.Ground(meeting.Normal).Length() >= FLAT;
    }
}
