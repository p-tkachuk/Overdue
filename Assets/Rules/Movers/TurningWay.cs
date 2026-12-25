using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>The way of a door that turns about its place.</summary>
    internal sealed class TurningWay : DoorWay
    {
        private const string DISTANCE = "distance";
        private const double USUAL_DISTANCE = 90;
        private const int OTHER_WAY = 2;
        private const int BY_ROLL = 64;
        private const int BY_PITCH = 128;
        private const int AWAY_FROM_THE_LEADER = 256;
        private const double TO_RADIANS = Math.PI / 180;

        // The cube that a door fills when it is not at angles of 0 goes so much farther.
        private const float FARTHER = 1;

        private readonly Level level;
        private readonly bool isAwayFromLeader;
        private readonly Vector3 turned;

        public TurningWay(Entity door, Level level)
            : base(door)
        {
            this.level = level;
            isAwayFromLeader = Wording.HasFlag(door, AWAY_FROM_THE_LEADER);
            float degrees = (float)Wording.NumberOf(door, DISTANCE, USUAL_DISTANCE);
            Vector3 axis = Wording.HasFlag(door, BY_ROLL) ? Vector3.UnitZ
                : Wording.HasFlag(door, BY_PITCH) ? Vector3.UnitX : Vector3.UnitY;
            turned = axis * (Wording.HasFlag(door, OTHER_WAY) ? -degrees : degrees);
        }

        public override float Length => turned.Length();

        public override Pose Home => new Pose(Door.Place, IsReversed ? turned : Vector3.Zero);

        public override Pose Away => new Pose(Door.Place, Door.Mover.AwayAngles);

        private Vector3 UsualAway => IsReversed ? Vector3.Zero : turned;

        public override void Begin() => Door.Mover.AwayAngles = UsualAway;

        public override void SetOut() =>
            Door.Mover.AwayAngles = isAwayFromLeader && IsToTheRightOf(level.Leader) ? -UsualAway : UsualAway;

        public override (Vector3 Lowest, Vector3 Highest) FindSpace()
        {
            if (Door.Angles == Vector3.Zero)
            {
                return (Door.Place + Door.Lowest, Door.Place + Door.Highest);
            }

            Vector3 farthest = Vector3.Max(Vector3.Abs(Door.Lowest), Vector3.Abs(Door.Highest));
            var cube = new Vector3(Math.Max(farthest.X, Math.Max(farthest.Y, farthest.Z)) + FARTHER);
            return (Door.Place - cube, Door.Place + cube);
        }

        private bool IsToTheRightOf(Entity leader)
        {
            if (leader == null)
            {
                return false;
            }

            Vector3 way = Door.Place - leader.Place;
            double yaw = leader.Angles.Y * TO_RADIANS;
            return way.X * Math.Sin(yaw) - way.Y * Math.Cos(yaw) > 0;
        }
    }
}
