using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes what the one who led when a level was entered has in his new blocks and no other: the first program has
    /// made him in a way of his own. He has it also when another one leads by now.
    /// </summary>
    internal static class EnteredFirst
    {
        private const int THE_MARK = 64;
        private const int THE_SECOND_MARK = 46;

        // His numbers for how he walks do not go by his speed.
        private static readonly (int At, float Number)[] WALKS_BY =
        {
            (WalkPlaces.EASED_SPEED_IN_PARTS, 15f), (WalkPlaces.HALF, 0.1f), (WalkPlaces.WIDTH, 24f),
            (WalkPlaces.WIDTH_AGAIN, 24f), (WalkPlaces.EASED_SPEED, 3f), (WalkPlaces.SHARE, 1f),
            (WalkPlaces.SPEED, 8f), (WalkPlaces.HALF_SPEED, 8f),
        };

        /// <param name="entity">The entity 1.</param>
        /// <param name="blocks">What a new one of his kind has. They are changed.</param>
        public static void Write(Entity entity, byte[] blocks)
        {
            var numbers = new Draft(blocks, Block.HEAD_SIZE);
            numbers.Whole(NewPlaces.GROUND_BITS, THE_MARK);
            numbers.Whole(NewPlaces.SECOND_GROUND_BITS, THE_SECOND_MARK);
            numbers.Whole(NewPlaces.STANDS_ON, SaveContents.WORLD);
            if (!NewWalk.IsFor(entity.Kind))
            {
                return;
            }

            var row = new Draft(blocks, Block.HEAD_SIZE + EntityPlaces.SIZE + Block.HEAD_SIZE);
            foreach ((int at, float number) in WALKS_BY)
            {
                row.Number(at, number);
            }

            row.Whole(WalkPlaces.YAW_AT_HOME, 0);
        }
    }
}
