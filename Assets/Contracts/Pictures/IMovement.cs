using Overdue.Chance;

namespace Overdue.Pictures
{
    /// <summary>
    /// How a picture moves, as its file describes it. It never changes, and may be read by any thread. Kept by the part
    /// Pictures; asked by those that draw pictures.
    /// </summary>
    public interface IMovement
    {
        /// <summary>Whether it is drawn smoothly when it is seen larger than it is, and not in squares.</summary>
        bool IsSmooth { get; }

        /// <summary>
        /// Whether the picture repeats beyond its edges. If not, the pixels at its edges go on.
        /// </summary>
        bool IsRepeated { get; }

        /// <summary>About how many bytes it takes up.</summary>
        long Size { get; }

        /// <summary>Begins to play it, from the start. Each that is made plays for itself.</summary>
        IMovingPicture Start(Dice dice);
    }

    /// <summary>A moving picture that is being played. Used by one thread at a time.</summary>
    public interface IMovingPicture
    {
        /// <summary>
        /// The pixels as they are now, as in <see cref="Picture.Pixels"/>. The array stays the same, and its content
        /// changes.
        /// </summary>
        byte[] Pixels { get; }

        /// <summary>
        /// Moves on by this many seconds. It is called once for each frame in which the picture is seen; one that is
        /// not seen stands still.
        /// </summary>
        /// <returns>Whether the pixels may have changed.</returns>
        bool Advance(float seconds);

        /// <summary>
        /// Goes on from a frame of an animation, whose number is that in its file. Does nothing for a number that it
        /// does not have, and for the other kinds of moving pictures.
        /// </summary>
        /// <returns>Whether the pixels may have changed.</returns>
        bool GoTo(int frame);
    }
}
