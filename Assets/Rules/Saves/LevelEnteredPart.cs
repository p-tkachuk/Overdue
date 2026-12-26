using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>When the level was entered.</summary>
    internal sealed class LevelEnteredPart : SizedPart
    {
        public LevelEnteredPart()
            : base(BlockKinds.LEVEL_ENTERED, Piece.NUMBER_SIZE)
        {
        }

        protected override void Read(Piece content, Story story) => story.Open.LevelEntered = content.Whole(0);

        protected override void Write(Story story, Draft content) =>
            content.Whole(0, SavedTime.OfPlayed(story.Open.LevelEntered));
    }
}
