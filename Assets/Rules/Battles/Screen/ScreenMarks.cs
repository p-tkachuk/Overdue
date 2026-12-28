using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Battles
{
    /// <summary>
    /// Shows at whom a choice is aimed: marks round faces and behind icons, the numbers of the icons, and why a strike
    /// cannot reach. None of it slides with the plaques.
    /// </summary>
    internal sealed class ScreenMarks
    {
        private const string TOO_FAR = ScreenPictures.FOLDER + "icon_oorange.png";
        private const string NOT_CLEAR = ScreenPictures.FOLDER + "icon_blos.png";
        private const int REASON_RISE = 32;

        private const double MIDDLE_ALPHA = 0.5, ALPHA_SWING = 0.2, SWING_SPEED = 10.0;
        private const int ICON_MARK_SIZE = 34;

        private const string LETTERS = "graphics/fonts/conchars.pcx";
        private const int LETTER_SIZE = 8, LETTERS_IN_ROW = 16;
        private const int LETTER_INDENT = 2, NUMBER_DROP = 1, POINTER_DROP = 11;
        private const char FIRST_NUMBER = '1', POINTER = '>';
        private const float FAINT = 0.3f;

        // The four sides of the mark of a face, from the corner of its plaque.
        private readonly (int X, int Y, int Width, int Height)[] faceSides =
        {
            (-2, -2, 68, 8), (-2, 58, 68, 8), (-2, 6, 8, 52), (58, 6, 8, 52),
        };

        private readonly IPlayersChoice choice;
        private readonly IPainter painter;
        private readonly Clock clock;

        public ScreenMarks(IPlayersChoice choice, IPainter painter, Clock clock)
        {
            this.choice = choice;
            this.painter = painter;
            this.clock = clock;
        }

        /// <summary>Adds why a strike cannot reach him at whom it is aimed, above his icon.</summary>
        public void PaintReason(List<Cutout> to)
        {
            string picture = choice.Aimed switch
            {
                Aimed.TooFar => TOO_FAR,
                Aimed.NotClear => NOT_CLEAR,
                _ => null,
            };
            bool isAtIcon = choice.AimedIcon >= 0 && choice.AimedIcon < choice.Icons.Count;
            if (picture != null && isAtIcon && choice.IsAiming && FindLeft(out int left))
            {
                var from = new Vector2(
                    PlaquePlaces.IconLeft(left, choice.AimedIcon), PlaquePlaces.ICON_TOP - REASON_RISE);
                painter.Picture(to, picture, from, null, Vector4.One);
            }
        }

        /// <summary>Adds the marks, and the numbers of the icons over them.</summary>
        /// <param name="aimedAt">Those at whom it is aimed, who say which side it is.</param>
        public void Paint(List<Cutout> to, IList<Fighter> aimedAt)
        {
            if (!FindLeft(out int left))
            {
                return;
            }

            Vector4 color = choice.IsKind ? PlaqueColor.GREEN : PlaqueColor.RED;
            color.W = (float)(MIDDLE_ALPHA - ALPHA_SWING * Math.Cos(SWING_SPEED * clock.Now));
            bool isParty = HasParty(aimedAt);
            PaintFaces(to, choice.IsWholeSide && isParty, color);
            PaintIcons(to, left, choice.IsWholeSide && !isParty, color);
            if (choice.IsAiming)
            {
                PaintNumbers(to, left);
            }
        }

        private static bool HasParty(IList<Fighter> aimedAt)
        {
            for (int at = 0; at < aimedAt.Count; at++)
            {
                if (aimedAt[at].Side == Side.Party)
                {
                    return true;
                }
            }

            return false;
        }

        // The left side of the plaque of who is asked. While nobody is, nothing is marked.
        private bool FindLeft(out int left)
        {
            IReadOnlyList<Fighter> party = choice.Party;
            for (int at = 0; at < party.Count; at++)
            {
                if (party[at] == choice.Asked)
                {
                    left = PlaquePlaces.Left(at, party.Count);
                    return true;
                }
            }

            left = 0;
            return false;
        }

        private void PaintFaces(List<Cutout> to, bool isAll, in Vector4 color)
        {
            int all = choice.Party.Count;
            for (int at = 0; at < all; at++)
            {
                if (!isAll && at != choice.AimedFace)
                {
                    continue;
                }

                int left = PlaquePlaces.Left(at, all);
                foreach ((int x, int y, int width, int height) in faceSides)
                {
                    PlaqueBox.Add(to, left + x, PlaquePlaces.TOP + y, width, height, color);
                }
            }
        }

        private void PaintIcons(List<Cutout> to, int left, bool isAll, in Vector4 color)
        {
            for (int at = 0; at < choice.Icons.Count; at++)
            {
                if (choice.Icons[at] != null && (isAll || at == choice.AimedIcon))
                {
                    PlaqueBox.Add(
                        to, PlaquePlaces.IconLeft(left, at) - 1, PlaquePlaces.ICON_TOP - 1, ICON_MARK_SIZE,
                        ICON_MARK_SIZE, color);
                }
            }
        }

        private void PaintNumbers(List<Cutout> to, int left)
        {
            for (int at = 0; at < choice.Icons.Count; at++)
            {
                bool isOpen = at == choice.AimedIcon && choice.Aimed == Aimed.Open;
                int x = PlaquePlaces.IconLeft(left, at) + LETTER_INDENT;
                PaintLetter(to, FIRST_NUMBER + at, x, PlaquePlaces.ICON_TOP + NUMBER_DROP, isOpen ? 1f : FAINT);
                if (isOpen)
                {
                    PaintLetter(to, POINTER, x, PlaquePlaces.ICON_TOP + POINTER_DROP, 1f);
                }
            }
        }

        private void PaintLetter(List<Cutout> to, int letter, int x, int y, float alpha)
        {
            var part = new Vector2(letter % LETTERS_IN_ROW, letter / LETTERS_IN_ROW) * LETTER_SIZE;
            painter.Part(
                to, LETTERS, new Vector2(x, y), part, new Vector2(LETTER_SIZE, LETTER_SIZE),
                new Vector4(1f, 1f, 1f, alpha));
        }
    }
}
