using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Levels
{
    /// <summary>
    /// Some bodies do not begin at the place that the map writes: doors that begin open, trains, and lifts. This puts
    /// them where they are at first, and gives the lifts their zones.
    /// </summary>
    internal static class FirstPlaces
    {
        // Flags of doors. The last three are for those that turn. Without the last two their hinges are upright.
        private const int BEGINS_OPEN = 1;
        private const int TURNS_THE_OTHER_WAY = 2;
        private const int ROLLS = 64;
        private const int PITCHES = 128;

        // What maps write as the angle of a door that does not slide along the ground.
        private const float UP = -1f;
        private const float DOWN = -2f;

        // What of a door or a lift stays where it was when nothing else is written.
        private const float USUAL_LIP = 8f;

        private const float DEGREES_OF_HALF_A_TURN = 180f;

        // How much smaller the zone of a lift is than the lift, and how far it reaches over it.
        private const float ZONE_LESS = 25f;
        private const float ZONE_OVER = 8f;

        /// <param name="level">One with all things in it, at the places that the map writes.</param>
        public static void PutAll(Level level)
        {
            foreach (Entity entity in level.Entities)
            {
                if (entity.Look.Body != 0)
                {
                    Put(entity, level);
                }
            }
        }

        private static void Put(Entity body, Level level)
        {
            bool isOpen = body.Words.HasFlag(BEGINS_OPEN);
            switch (MapClasses.NameOf(body.Words))
            {
                case MapClasses.DOOR when isOpen:
                    body.PutAt(body.Place + WayOf(body), body.Angles);
                    break;
                case MapClasses.TURNING_DOOR when isOpen:
                    body.PutAt(body.Place, TurnOf(body.Words));
                    break;
                case MapClasses.TRAIN:
                    PutTrain(body, level);
                    break;
                case MapClasses.LIFT:
                    PutLift(body, level.Find(body.Number + 1));
                    break;
            }
        }

        // How far a door slides, and where to.
        private static Vector3 WayOf(Entity door)
        {
            Vector3 direction = DirectionOf(door.Words.ReadNumber(MapKeys.YAW));
            float length = Vector3.Dot(Vector3.Abs(direction), door.Highest - door.Lowest);
            float lip = door.Words.ReadNumber(MapKeys.LIP);
            return direction * (length - (lip == 0 ? USUAL_LIP : lip));
        }

        private static Vector3 DirectionOf(float angle)
        {
            if (angle == UP)
            {
                return Vector3.UnitZ;
            }

            if (angle == DOWN)
            {
                return -Vector3.UnitZ;
            }

            double yaw = angle * Math.PI / DEGREES_OF_HALF_A_TURN;
            return new Vector3((float)Math.Cos(yaw), (float)Math.Sin(yaw), 0);
        }

        private static Vector3 TurnOf(IReadOnlyDictionary<string, string> door)
        {
            float written = door.ReadNumber(MapKeys.TURN);
            float turn = door.HasFlag(TURNS_THE_OTHER_WAY) ? -written : written;
            if (door.HasFlag(ROLLS))
            {
                return new Vector3(0, 0, turn);
            }

            return door.HasFlag(PITCHES) ? new Vector3(turn, 0, 0) : new Vector3(0, turn, 0);
        }

        // The lowest corner of its box is what goes from corner to corner of the way.
        private static void PutTrain(Entity train, Level level)
        {
            string target = train.Words.Read(MapKeys.TARGET);
            if (target == null)
            {
                return;
            }

            foreach (Entity entity in level.Entities)
            {
                if (entity.Words.Has(MapKeys.NAME, target) && MapClasses.NameOf(entity.Words) == MapClasses.CORNER)
                {
                    train.PutAt(entity.Place - train.Lowest, train.Angles);
                    return;
                }
            }
        }

        // The map has it up, and it begins down. Its zone stands still while it goes, and reaches over the whole way.
        private static void PutLift(Entity lift, Entity zone)
        {
            Vector3 up = lift.Place;
            Vector3 down = up - new Vector3(0, 0, WayOfLift(lift));
            lift.PutAt(down, lift.Angles);
            zone.Lowest = new Vector3(
                up.X + lift.Lowest.X + ZONE_LESS, up.Y + lift.Lowest.Y + ZONE_LESS, down.Z + lift.Highest.Z);
            zone.Highest = new Vector3(
                up.X + lift.Highest.X - ZONE_LESS, up.Y + lift.Highest.Y - ZONE_LESS,
                up.Z + lift.Highest.Z + ZONE_OVER);
        }

        // Without a height it goes down by its own, of which its lip is left.
        private static float WayOfLift(Entity lift)
        {
            float height = lift.Words.ReadNumber(MapKeys.HEIGHT);
            if (height != 0)
            {
                return height;
            }

            float lip = lift.Words.ReadNumber(MapKeys.LIP);
            return lift.Highest.Z - lift.Lowest.Z - (lip != 0 ? lip : USUAL_LIP);
        }
    }
}
