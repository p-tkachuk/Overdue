using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>
    /// A font of the game. Its letters are of different widths. A letter is a character up to 255, whose number is its
    /// place in the font; every other one is seen as "?". All places are whole numbers on the screen of 640 by 480,
    /// and those of a text are its upper left corner. Kept by <see cref="IPainter"/>.
    /// </summary>
    public interface IFont
    {
        /// <summary>How high a line is. The next line begins one further down.</summary>
        int Height { get; }

        /// <summary>How far a text goes that <see cref="Line"/> writes. 0 for an empty one.</summary>
        int Width(string text);

        /// <summary>Writes a text in one line, whatever is in it: a line break is a letter like others.</summary>
        /// <param name="color">What the colours of the font and their alpha are multiplied by.</param>
        /// <returns>How far it goes.</returns>
        int Line(List<Cutout> to, string text, int x, int y, Vector4 color);

        /// <summary>
        /// Writes a text that is broken into lines between its words, at line breaks and where the room ends.
        /// </summary>
        /// <param name="to">Null to write nothing and only learn how far down it goes.</param>
        /// <param name="shown">
        /// So many characters from its start are seen; spaces and line breaks count as well. The rest is not written,
        /// and takes its room all the same.
        /// </param>
        /// <returns>Where the next line would have its top.</returns>
        int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue);
    }

    /// <summary>The room that a text flows in.</summary>
    public readonly struct TextRoom
    {
        /// <param name="left">Where every line but the first begins.</param>
        /// <param name="right">What a word has to end before.</param>
        /// <param name="x">Where the first line begins.</param>
        /// <param name="y">The top of the first line.</param>
        /// <param name="last">
        /// The lowest top that a line may have. A line that would be below it is not written, and none after it.
        /// </param>
        public TextRoom(int left, int right, int x, int y, int last = int.MaxValue)
        {
            Left = left;
            Right = right;
            X = x;
            Y = y;
            Last = last;
        }

        public int Left { get; }

        public int Right { get; }

        public int X { get; }

        public int Y { get; }

        public int Last { get; }
    }
}
