using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>
    /// What the menus, the pages of the party, shops and battles have in common beside controls: it only paints, and
    /// the player does nothing with it. Kept by the part Painting, one for the program; asked by Menus, Screens and
    /// Battles. Used by one thread.
    /// </summary>
    public interface IPanels
    {
        /// <summary>Adds a frame round a box, a thicker one when it has a title.</summary>
        /// <param name="title">
        /// What is written over the frame, from its left side on; null for nothing. An empty one is a title too: of it
        /// only the thicker frame is seen.
        /// </param>
        /// <param name="isLit">Whether it is the bright frame of what has the keys.</param>
        /// <param name="isCentered">Whether the title stands above its middle instead.</param>
        void Panel(
            List<Cutout> to, Vector2 from, Vector2 size, string title = null, bool isLit = false,
            bool isCentered = false);

        /// <summary>Adds a bar with its title and figures.</summary>
        /// <param name="from">The upper left corner of the bar itself.</param>
        void Bar(List<Cutout> to, Vector2 from, FigureBar bar);

        /// <summary>Adds the frame of a column and the picture in it.</summary>
        /// <param name="hasPicture">Whether the picture is wanted. The frame is there in any case.</param>
        void Column(List<Cutout> to, PanelColumn column, bool hasPicture);

        /// <summary>Adds the name of a column on its band, which lies over what is in the column.</summary>
        void ColumnName(List<Cutout> to, PanelColumn column);

        /// <summary>Adds the line of help all along the foot of the screen.</summary>
        /// <param name="text">Null or empty for the line alone.</param>
        void HelpLine(List<Cutout> to, string font, string text, Vector4 color);
    }

    /// <summary>One of the high columns side by side of which the player chooses one by pointing at it.</summary>
    public sealed class PanelColumn
    {
        public Vector2 From { get; set; }

        public Vector2 Size { get; set; }

        /// <summary>A line feed breaks it, but is a space while the column is chosen.</summary>
        public string Name { get; set; }

        /// <summary>Which of the three moving pictures it has, from 0.</summary>
        public int Picture { get; set; }

        /// <summary>Its name is at its top then, and in its middle else.</summary>
        public bool IsChosen { get; set; }

        /// <summary>It cannot be chosen now.</summary>
        public bool IsDim { get; set; }
    }
}
