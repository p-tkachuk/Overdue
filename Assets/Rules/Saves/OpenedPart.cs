using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>When the open windows opened, by the same places as in <see cref="WindowsPart"/>.</summary>
    internal sealed class OpenedPart : SizedPart
    {
        public OpenedPart()
            : base(BlockKinds.WINDOWS_OPENED, OpenDialogs.PLACES * Piece.NUMBER_SIZE)
        {
        }

        protected override void Read(Piece content, Story story)
        {
            for (int place = 0; place < OpenDialogs.PLACES; place++)
            {
                int number = story.Open.Windows[place].Number;
                story.Open.Put(place, new OpenWindow(number, content.Whole(place * Piece.NUMBER_SIZE)));
            }
        }

        protected override void Write(Story story, Draft content)
        {
            for (int place = 0; place < OpenDialogs.PLACES; place++)
            {
                content.Whole(place * Piece.NUMBER_SIZE, SavedTime.OfPlayed(story.Open.Windows[place].Opened));
            }
        }
    }
}
