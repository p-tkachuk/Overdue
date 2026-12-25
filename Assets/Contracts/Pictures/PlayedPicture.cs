using Overdue.Chance;

namespace Overdue.Pictures
{
    /// <summary>
    /// A moving picture as somebody plays it in a window or a menu. Made and moved on by the one whose window it is;
    /// drawn by Unity's side, which takes the pixels anew whenever <see cref="Changes"/> is another number.
    /// </summary>
    public sealed class PlayedPicture
    {
        private readonly IMovingPicture moving;

        /// <param name="picture">One that moves.</param>
        public PlayedPicture(Picture picture, Dice dice)
        {
            Picture = picture;
            moving = picture.Movement.Start(dice);
        }

        /// <summary>How it starts, and how large it is.</summary>
        public Picture Picture { get; }

        /// <summary>As they are now, in the order of <see cref="Pictures.Picture.Pixels"/>.</summary>
        public byte[] Pixels => moving.Pixels;

        /// <summary>Goes up whenever the pixels may have changed.</summary>
        public int Changes { get; private set; }

        /// <summary>Moves on. Once for each frame in which it is seen; one that is not seen stands still.</summary>
        public void Advance(float seconds) => Note(moving.Advance(seconds));

        /// <summary>Goes on from a frame of an animation.</summary>
        public void GoTo(int frame) => Note(moving.GoTo(frame));

        private void Note(bool hasChanged)
        {
            if (hasChanged)
            {
                Changes++;
            }
        }
    }
}
