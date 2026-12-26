using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>The numbers of the open windows by their places. 0 is none.</summary>
    internal sealed class WindowsPart : SizedPart
    {
        public WindowsPart()
            : base(BlockKinds.WINDOWS, OpenDialogs.PLACES * Piece.NUMBER_SIZE)
        {
        }

        protected override void Read(Piece content, Story story)
        {
            for (int place = 0; place < OpenDialogs.PLACES; place++)
            {
                // The other half of a window is in a block of its own.
                long opened = story.Open.Windows[place].Opened;
                story.Open.Put(place, new OpenWindow(content.Whole(place * Piece.NUMBER_SIZE), opened));
            }
        }

        protected override void Write(Story story, Draft content)
        {
            for (int place = 0; place < OpenDialogs.PLACES; place++)
            {
                content.Whole(place * Piece.NUMBER_SIZE, story.Open.Windows[place].Number);
            }
        }
    }
}
