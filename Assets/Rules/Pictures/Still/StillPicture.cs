namespace Overdue.Pictures
{
    /// <summary>A picture that does not move, and what the pixels of its file consist of.</summary>
    internal sealed class StillPicture
    {
        public StillPicture(Picture picture, Channels channels)
        {
            Picture = picture;
            Channels = channels;
        }

        public Picture Picture { get; }

        public Channels Channels { get; }
    }
}
