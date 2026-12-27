using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>
    /// Makes the cutouts of which windows, menus, shops and other screens are put together: letters, pictures and
    /// frames. Whoever paints has a list of his own, and adds to it from the back to the front. Kept by the part
    /// Dialogs, one for the program; asked by the parts that show something flat, and by Play. Used by one thread.
    /// </summary>
    public interface IPainter
    {
        /// <summary>The font of a name, such as "thin12". The case of the name does not count.</summary>
        /// <returns>Null when there is none, or when its picture is none of a font.</returns>
        IFont Font(string name);

        /// <summary>Adds a whole picture.</summary>
        /// <param name="name">The path of its file.</param>
        /// <param name="from">Its upper left corner.</param>
        /// <param name="size">Null for its own size; else it is stretched.</param>
        /// <param name="color">What its colours and its alpha are multiplied by.</param>
        /// <returns>False when there is no such picture. Nothing is added then.</returns>
        bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color);

        /// <summary>Adds a part of a picture in its own size.</summary>
        /// <param name="name">The path of its file.</param>
        /// <param name="from">The upper left corner of the part on the screen.</param>
        /// <param name="partFrom">Its upper left corner in the picture.</param>
        /// <param name="size">Its size in both.</param>
        /// <param name="color">What its colours and its alpha are multiplied by; null for nothing.</param>
        /// <returns>False when there is no such picture. Nothing is added then.</returns>
        bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null);

        /// <summary>
        /// Adds a frame round a box, from a picture of 64 by 64: a wreath of squares of 16 outside the box.
        /// </summary>
        /// <param name="from">The upper left corner of the box.</param>
        /// <param name="size">The size of the box.</param>
        /// <returns>False when there is no such picture. Nothing is added then.</returns>
        bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size);

        /// <summary>
        /// Has a picture that is an animation go on from one of its frames, wherever it is painted. Nothing happens
        /// for a picture that is not there or is none, or that has no such frame.
        /// </summary>
        /// <param name="name">The path of its file.</param>
        /// <param name="frame">The number of the frame as its file has it.</param>
        void GoTo(string name, int frame);

        /// <summary>
        /// Moves the pictures on that move. Asked by Play once a frame, before anybody paints. Those that nobody has
        /// painted since it was asked last stand still.
        /// </summary>
        void Advance(float seconds);
    }
}
