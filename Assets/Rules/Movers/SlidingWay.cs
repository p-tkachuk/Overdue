using System;
using System.Numerics;
using Overdue.Levels;
using Overdue.Settings;

namespace Overdue.Movers
{
    /// <summary>The straight way of a door that slides.</summary>
    internal sealed class SlidingWay : DoorWay
    {
        private const string ORIGIN = "origin";
        private const string DIRECTION = "angle";
        private const string LIP = "lip";
        private const double USUAL_LIP = 8;
        private const double UPWARDS = -1;
        private const double DOWNWARDS = -2;
        private const double TO_RADIANS = Math.PI / 180;

        // A door that the player can use himself, and that goes nowhere all the same if its way is no longer than this.
        private const string ENTRY = "sequence";
        private const string FOR_THE_PLAYER = "9999:9999";
        private const float NOWHERE = 1;

        private readonly Choices choices;
        private readonly Vector3 origin;
        private readonly Vector3 way;

        // Our mend for a door that goes nowhere: straight up instead.
        private readonly bool isStuck;
        private readonly Vector3 upwards;

        public SlidingWay(Entity door, Choices choices)
            : base(door)
        {
            this.choices = choices;
            origin = Wording.PlaceOf(door, ORIGIN);
            float lip = (float)Wording.NumberOf(door, LIP, USUAL_LIP);
            Vector3 size = door.Highest - door.Lowest;
            Vector3 direction = DirectionOf(Wording.NumberOf(door, DIRECTION));

            // Between two planes that are square to the direction and just hold the box.
            float length = Vector3.Dot(size, Vector3.Abs(direction)) - lip;
            way = direction * length;
            isStuck = length < NOWHERE && Wording.TextOf(door, ENTRY) == FOR_THE_PLAYER;
            upwards = Vector3.UnitZ * (size.Z - lip);
        }

        public override float Length => Way.Length();

        public override Pose Home => IsReversed ? FarEnd : AtOrigin;

        public override Pose Away => IsReversed ? AtOrigin : FarEnd;

        private Pose AtOrigin => new Pose(origin, Door.Angles);

        private Pose FarEnd => new Pose(origin + Way, Door.Angles);

        private Vector3 Way => isStuck && IsMended ? upwards : way;

        // One that has gone up already comes down the same way, whatever the player has chosen meanwhile.
        private bool IsMended =>
            choices.MendsStuckDoor || Vector3.Distance(Door.Place, origin) > way.Length() + NOWHERE;

        public override (Vector3 Lowest, Vector3 Highest) FindSpace() =>
            (origin + Door.Lowest, origin + Door.Highest);

        private static Vector3 DirectionOf(double angle)
        {
            if (angle == UPWARDS)
            {
                return Vector3.UnitZ;
            }

            return angle == DOWNWARDS
                ? -Vector3.UnitZ
                : new Vector3((float)Math.Cos(angle * TO_RADIANS), (float)Math.Sin(angle * TO_RADIANS), 0);
        }
    }
}
