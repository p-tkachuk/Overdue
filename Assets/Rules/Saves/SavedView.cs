using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// The block about how the camera looks. It begins with the kind of camera, of which the first program has five;
    /// here only one is told from the others, the one that looks out of the leader's eyes.
    /// </summary>
    internal static class SavedView
    {
        /// <summary>The kind that follows the leader while the player lets him stand.</summary>
        public const int FOLLOWS = 1;

        /// <summary>Where the kind stands.</summary>
        public const int KIND = 0;

        private const int FROM_HIS_EYES = 4;

        /// <param name="view">Null when there is no block.</param>
        public static bool IsFromHisEyes(Piece? view) =>
            view is Piece there && there.Length >= Piece.NUMBER_SIZE && there.Whole(KIND) == FROM_HIS_EYES;

        /// <summary>Writes the kind when it is not the same any more. Any other is left as it was.</summary>
        public static void Write(Level level, LevelBlocks blocks)
        {
            Piece? view = blocks.Find(BlockKinds.CAMERA);
            if (view is Piece there && there.Length >= Piece.NUMBER_SIZE
                && IsFromHisEyes(view) != level.IsSeenFromHisEyes)
            {
                blocks.Change(BlockKinds.CAMERA).Whole(KIND, level.IsSeenFromHisEyes ? FROM_HIS_EYES : FOLLOWS);
            }
        }
    }
}
