using System.Numerics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// The way of a door, a button or a lift between its two ends, and how fast it goes, as its words and its body say
    /// it: where it is now does not matter.
    /// </summary>
    internal sealed class DrawnWay
    {
        // By how much it stops short when its word says nothing.
        private const float LIP_OF_DOOR = 8f;
        private const float LIP_OF_BUTTON = 4f;
        private const float LIP_OF_LIFT = 8f;

        // In degrees.
        private const int USUAL_TURN = 90;

        // In units or degrees a second. The word of a lift is ten times as much as it goes.
        private const float SPEED_OF_DOOR = 100f;
        private const float SPEED_OF_BUTTON = 40f;
        private const float SPEED_OF_LIFT = 20f;
        private const double PARTS_OF_LIFT_SPEED = 10;

        private DrawnWay(Vector3 first, Vector3 second, Vector3 heading, float length, float speed)
        {
            First = first;
            Second = second;
            Heading = heading;
            Length = length;
            Speed = speed;
        }

        /// <summary>
        /// Where it is at home, but for a lift, which is away there. A place, or the angles of a door that turns.
        /// </summary>
        public Vector3 First { get; }

        public Vector3 Second { get; }

        /// <summary>The direction in which it goes, or the axis about which it turns; nothing for a lift.</summary>
        public Vector3 Heading { get; }

        /// <summary>
        /// In units or degrees. It is below 0 for a door that stops short by more than its size, or turns back.
        /// </summary>
        public float Length { get; }

        /// <summary>In a second, as long as it goes alone.</summary>
        public float Speed { get; }

        /// <param name="name">Its class in small letters.</param>
        public static DrawnWay Of(Entity entity, string name) => name switch
        {
            Classes.LIFT => OfLift(entity),
            Classes.TURNING_DOOR => Turning(entity),
            Classes.BUTTON => Sliding(entity, LIP_OF_BUTTON, SPEED_OF_BUTTON, false),
            _ => Sliding(
                entity, LIP_OF_DOOR, SPEED_OF_DOOR,
                (entity.Words.Whole(WordKeys.FLAGS) & FlagBits.DOOR_BEGINS_AWAY) != 0),
        };

        /// <summary>The axis about which something turns by its flags: about the yaw when they name no other.</summary>
        /// <param name="byRoll">The bit that names the roll.</param>
        /// <param name="byPitch">The bit that names the pitch.</param>
        /// <returns>1 or -1 for that one of pitch, yaw and roll, and 0 for the others.</returns>
        public static Vector3 AxisOf(int flags, int byRoll, int byPitch)
        {
            Vector3 axis = (flags & byRoll) != 0 ? Vector3.UnitZ
                : (flags & byPitch) != 0 ? Vector3.UnitX : Vector3.UnitY;
            return (flags & FlagBits.TURNS_BACK) != 0 ? -axis : axis;
        }

        private static Vector3 PlaceOf(Entity entity) => entity.Words.Three(WordKeys.PLACE);

        private static DrawnWay Sliding(Entity entity, float usualLip, float usualSpeed, bool beginsAway)
        {
            Vector3 heading = Saves.Heading.Of(entity.Words.Number(WordKeys.ANGLE));

            // As long as the body is in that direction.
            Vector3 size = Vector3.Abs((entity.Highest - entity.Lowest) * heading);
            float length = size.X + size.Y + size.Z - entity.Words.Number(WordKeys.LIP, usualLip);
            Vector3 drawn = PlaceOf(entity);
            Vector3 other = drawn + heading * length;
            float speed = entity.Words.Number(WordKeys.SPEED, usualSpeed);
            return beginsAway
                ? new DrawnWay(other, drawn, heading, length, speed)
                : new DrawnWay(drawn, other, heading, length, speed);
        }

        private static DrawnWay Turning(Entity entity)
        {
            int flags = entity.Words.Whole(WordKeys.FLAGS);
            int distance = entity.Words.Whole(WordKeys.DISTANCE);
            if (distance == 0)
            {
                distance = USUAL_TURN;
            }

            Vector3 axis = AxisOf(flags, FlagBits.DOOR_TURNS_BY_ROLL, FlagBits.DOOR_TURNS_BY_PITCH);
            Vector3 other = distance * axis;
            float speed = entity.Words.Number(WordKeys.SPEED, SPEED_OF_DOOR);
            return (flags & FlagBits.DOOR_BEGINS_AWAY) != 0
                ? new DrawnWay(other, Vector3.Zero, -axis, distance, speed)
                : new DrawnWay(Vector3.Zero, other, axis, distance, speed);
        }

        private static DrawnWay OfLift(Entity entity)
        {
            Vector3 upper = PlaceOf(entity);

            // Without a height it goes down by its own, of which its lip is left.
            float height = (float)entity.Words.Number(WordKeys.HEIGHT);
            float way = height != 0
                ? height : entity.Highest.Z - entity.Lowest.Z - entity.Words.Number(WordKeys.LIP, LIP_OF_LIFT);
            Vector3 lower = upper - Vector3.UnitZ * way;
            double speed = entity.Words.Number(WordKeys.SPEED) / PARTS_OF_LIFT_SPEED;
            return new DrawnWay(upper, lower, Vector3.Zero, 0f, speed != 0 ? (float)speed : SPEED_OF_LIFT);
        }
    }
}
