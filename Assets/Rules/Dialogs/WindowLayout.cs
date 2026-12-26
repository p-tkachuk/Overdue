using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;

namespace Overdue.Dialogs
{
    /// <summary>Where everything in a window stands, on the screen.</summary>
    internal sealed class WindowLayout
    {
        // What a page can leave out.
        private const int USUAL_WIDTH = 320;
        private const int USUAL_TOP = 24;
        private const int MIDDLE = 320;
        private const int LEAST_HEIGHT = 120;

        // How far down there is room in a window that grows with its text.
        private const int MOST_HEIGHT = 360;

        // Between the edges of the window and its text.
        private const int RIM = 16;

        // How far the text of a choice stands behind its mark.
        private const int BEHIND_MARK = 16;

        private readonly List<ChoiceRow> choices = new List<ChoiceRow>();
        private readonly int left;
        private readonly int right;
        private readonly int last;

        // Half of a line and what lies below it.
        private readonly int gap;

        public WindowLayout(WindowPage page, IFont font)
        {
            Font = font;
            int width = page.Width ?? USUAL_WIDTH;
            int fromLeft = page.Left ?? MIDDLE - width / 2;
            int top = page.Top ?? USUAL_TOP;
            left = fromLeft + RIM;
            right = fromLeft + width - RIM;
            last = top + (page.Height ?? MOST_HEIGHT) - RIM;
            gap = (font.Height + 1) / 2;

            int end = Arrange(page, top + RIM);
            Corner = new Vector2(fromLeft, top);
            Size = new Vector2(width, page.Height ?? Math.Max(LEAST_HEIGHT, end + RIM - top));
        }

        public IFont Font { get; }

        /// <summary>The upper left corner of the window.</summary>
        public Vector2 Corner { get; }

        public Vector2 Size { get; }

        public TextRoom Title { get; private set; }

        public TextRoom Body { get; private set; }

        /// <summary>The choices that the window offers, from the top.</summary>
        public IReadOnlyList<ChoiceRow> Choices => choices;

        public bool Encloses(Vector2 place) =>
            IsBetween(place.X, Corner.X, Corner.X + Size.X) && IsBetween(place.Y, Corner.Y, Corner.Y + Size.Y);

        /// <summary>The number of the choice at a place, whether it is painted or not; null for none.</summary>
        public int? ChoiceAt(Vector2 place)
        {
            foreach (ChoiceRow choice in choices)
            {
                if (IsBetween(place.X, left, right) && IsBetween(place.Y, choice.Top, choice.End))
                {
                    return choice.Choice.Number;
                }
            }

            return null;
        }

        // The edges belong to it.
        private static bool IsBetween(float at, float from, float to) => at >= from && at <= to;

        // One below the other. What comes back is where they end.
        private int Arrange(WindowPage page, int y)
        {
            bool hasBody = page.Body.Length > 0;
            Title = RoomAt(y);
            y = EndOf(page.Title, Title);
            y += page.Title.Length > 0 && hasBody ? gap : 0;
            Body = RoomAt(y);
            y = EndOf(page.Body, Body);
            y += hasBody && page.HasChoices ? gap : 0;
            foreach (PageChoice choice in page.Choices)
            {
                var room = new TextRoom(left + BEHIND_MARK, right, left + BEHIND_MARK, y + gap, last);
                int end = EndOf(choice.Text, room);
                choices.Add(new ChoiceRow(choice, y, end, left, room));
                y = end;
            }

            return y;
        }

        private TextRoom RoomAt(int y) => new TextRoom(left, right, left, y, last);

        private int EndOf(string text, in TextRoom room) => Font.Flow(null, text, room, Vector4.One);
    }

    /// <summary>Where a choice stands.</summary>
    internal readonly struct ChoiceRow
    {
        public ChoiceRow(PageChoice choice, int top, int end, int mark, in TextRoom room)
        {
            Choice = choice;
            Top = top;
            End = end;
            Mark = mark;
            Room = room;
        }

        public PageChoice Choice { get; }

        /// <summary>From where to where the choice can be pointed at.</summary>
        public int Top { get; }

        public int End { get; }

        /// <summary>Where its mark stands from the left, in its first line.</summary>
        public int Mark { get; }

        /// <summary>The room of its text.</summary>
        public TextRoom Room { get; }
    }
}
