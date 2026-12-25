using System;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Makes the block about how somebody walks for one that had none. He does nothing in it: what he does now is laid
    /// over it.
    /// </summary>
    internal static class NewWalk
    {
        private const int IN_USE = 1;

        // What stands there for everybody.
        private const float HALF = 0.5f;
        private const float WIDTH = 24f;
        private const float SHARE = 0.6f;
        private const double EASED_PARTS = 4;

        // A scavenger looks for things of this class.
        private const int LOOKS_FOR_LITTER = 5;
        private const string LITTER = "item_trash";

        /// <summary>
        /// Whether one of a kind has such a block: a scavenger too, although nothing else is known of how he walks.
        /// </summary>
        /// <param name="kind">Null for none.</param>
        public static bool IsFor(EntityKind kind) =>
            WalkMaker.Walks(kind) || (kind != null && kind.Nature == Nature.Scavenger);

        /// <param name="entity">Of one of these kinds.</param>
        /// <returns>With its head.</returns>
        public static byte[] Make(Entity entity)
        {
            byte[] block = BlockBuilder.Empty(BlockKinds.WALK, WalkPlaces.SIZE);
            var row = new Draft(block, Block.HEAD_SIZE);
            row.Whole(WalkPlaces.IS_USED, IN_USE);
            row.Whole(WalkPlaces.NUMBER, entity.Number);
            row.Number(WalkPlaces.HALF, HALF);
            row.Number(WalkPlaces.WIDTH, WIDTH);
            row.Number(WalkPlaces.WIDTH_AGAIN, WIDTH);
            row.Number(WalkPlaces.SHARE, SHARE);
            row.Whole(WalkPlaces.YAW_AT_HOME, Words.CutOff(YawAtHome(entity)));
            if (entity.Kind.Nature == Nature.Scavenger)
            {
                row.Whole(WalkPlaces.DOES, LOOKS_FOR_LITTER);
                row.Field(WalkPlaces.LOOKS_FOR, LITTER.Length + 1, LITTER);
            }
            else
            {
                WriteSpeeds(row, entity.Kind.Speed);
            }

            return block;
        }

        private static void WriteSpeeds(Draft row, double speed)
        {
            // For a speed of 1 this is without an end, and is to be so.
            double eased = speed == 0 ? 0 : speed / Math.Log(speed);
            row.Number(WalkPlaces.EASED_SPEED, (float)eased);
            row.Number(WalkPlaces.EASED_SPEED_IN_PARTS, (float)(EASED_PARTS * eased));
            row.Number(WalkPlaces.SPEED, (float)speed);
            row.Number(WalkPlaces.HALF_SPEED, (float)(speed / 2));
        }

        // The yaw that the map has given him. Who was made since has the one with which he stands there.
        private static double YawAtHome(Entity entity)
        {
            if (entity.Words.Find(WordKeys.ANGLES).Length > 0)
            {
                return entity.Words.Three(WordKeys.ANGLES).Y;
            }

            return entity.Words.Find(WordKeys.ANGLE).Length > 0 || entity.Words.Find(WordKeys.PLACE).Length > 0
                ? entity.Words.Number(WordKeys.ANGLE) : entity.Angles.Y;
        }
    }
}
