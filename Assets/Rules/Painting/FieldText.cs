using System;

namespace Overdue.Painting
{
    /// <summary>
    /// The text of a field to type in as it lies in the field at this moment. Numbers that do not fit the text count as
    /// the nearest that do.
    /// </summary>
    internal readonly struct FieldText
    {
        /// <summary>How far the text stands from the left side of the field.</summary>
        public const int BEFORE = 2;

        private readonly IFont font;
        private readonly string text;
        private readonly int first;
        private readonly int mark;

        /// <param name="font">Null when there is none: then letters take no room.</param>
        public FieldText(EditField field, IFont font)
        {
            this.font = font;
            text = field.Text ?? string.Empty;
            first = Math.Clamp(field.First, 0, text.Length);
            mark = Math.Clamp(field.Mark, 0, text.Length);
            Room = field.Width - BEFORE;
        }

        /// <summary>The width that there is for it.</summary>
        public int Room { get; }

        /// <summary>From the first letter that is shown to the last of all, whether there is room for it or not.</summary>
        public string Shown => text.Substring(first);

        /// <summary>How far it goes from the first letter that is shown to the mark; 0 when that is before it.</summary>
        public int WidthToMark => mark > first ? font?.Width(text.Substring(first, mark - first)) ?? 0 : 0;
    }
}
