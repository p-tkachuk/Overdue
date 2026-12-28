using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// Paints what the player has collected: the sets with all their pictures, and the box that tells of one.
    /// </summary>
    internal sealed class CollectedPainter
    {
        private const string NAME_FONT = "_main12", COUNT_FONT = "_anox10";

        private const int RIGHT = 620, BETWEEN_PICTURES = 5;

        private const int LINE_RIGHT = 621, LINE_HEIGHT = 2;

        private const int COUNT_MIDDLE = 126, COUNT_TOP = 405;

        private const char UNKNOWN = '?', SPACE = ' ';

        private static readonly Vector2 BOX = new Vector2(56f, 254f), BOX_SIZE = new Vector2(140f, 171f);
        private static readonly Vector2 HINT = new Vector2(59f, 254f), HINT_SIZE = new Vector2(134f, 171f);
        private static readonly Vector2 NAME_SIZE = new Vector2(140f, 48f);

        private readonly PageLook look;

        public CollectedPainter(PageLook look)
        {
            this.look = look;
        }

        /// <summary>Adds the box at the left.</summary>
        /// <param name="told">The set that it tells of; null for a hint.</param>
        public void PaintBox(List<Cutout> to, CollectedSet told)
        {
            look.PaintBox(to, BOX, BOX_SIZE, null, false);
            if (told == null)
            {
                look.PaintMiddle(to, NAME_FONT, look.Text("CollectAllHint"), HINT, HINT_SIZE, PageLook.CYAN);
                return;
            }

            string name = look.Text(told.IsKnown ? told.Set.Name : "CollectThisThing");
            look.PaintMiddle(to, NAME_FONT, name, BOX, NAME_SIZE, PageLook.CYAN);
            PaintPicture(to, told, told.IsKnown, told.Set.PlaceInBox);
            IFont font = look.Painter.Font(COUNT_FONT);
            if (told.IsKnown && font != null)
            {
                string count = FormattableString.Invariant($"{told.Count}/{told.Set.Most}");
                font.Line(to, count, COUNT_MIDDLE - font.Width(count) / 2, COUNT_TOP, PageLook.CYAN);
            }
        }

        /// <summary>Adds the name of a set, the line below it, and a picture for each that there is to find.</summary>
        public void PaintSet(List<Cutout> to, CollectedSet collected)
        {
            CollectableSet set = collected.Set;
            string name = look.Text(set.Name);
            if (!collected.IsKnown)
            {
                name = string.Concat(name.Select(letter => letter == SPACE ? SPACE : UNKNOWN));
            }

            IFont font = look.Painter.Font(NAME_FONT);
            font?.Line(to, name, RIGHT - font.Width(name), set.NameTop, PageLook.CYAN);
            PaintLine(to, new Vector2(set.LineLeft, set.LineTop));

            int found = collected.IsKnown ? collected.Count : 0;
            int inRow = set.Most / set.PictureTops.Count;
            float step = set.Size.X + BETWEEN_PICTURES;
            float left = RIGHT + BETWEEN_PICTURES - inRow * step;
            for (int number = 0; number < set.Most; number++)
            {
                var place = new Vector2(left + number % inRow * step, set.PictureTops[number / inRow]);
                PaintPicture(to, collected, number < found, place);
            }
        }

        private void PaintPicture(List<Cutout> to, CollectedSet collected, bool isFound, Vector2 place) =>
            look.Painter.Picture(to, collected.PictureOf(isFound), place, collected.Set.Size, Vector4.One);

        // From black at the left to cyan at the right.
        private static void PaintLine(List<Cutout> to, Vector2 from)
        {
            float bottom = from.Y + LINE_HEIGHT;
            to.Add(new Cutout(
                null, new CutoutCorner(from, PageLook.BLACK),
                new CutoutCorner(new Vector2(LINE_RIGHT, from.Y), PageLook.CYAN),
                new CutoutCorner(new Vector2(LINE_RIGHT, bottom), PageLook.CYAN),
                new CutoutCorner(new Vector2(from.X, bottom), PageLook.BLACK), Vector2.Zero, Vector2.Zero));
        }
    }
}
