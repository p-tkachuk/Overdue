using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// The line at the foot of the screen, which says what the player points at. It stays where it is when all else
    /// slides.
    /// </summary>
    internal sealed class HelpLine
    {
        private const string FONT = "_anox10";
        private const string PICTURE = ShopPictures.BARS + "borders.bmp";

        // The line is made of squares, of a picture in which they lie one below the other.
        private const int SQUARE = 19;
        private const int LAST_SQUARE = 444;
        private const int TOP = 460;

        private const int TEXT_LEFT = 6;
        private const int TEXT_TOP = TOP + 1;

        private readonly IPainter painter;
        private readonly IGameTexts texts;
        private readonly Pointer pointer;

        public HelpLine(IPainter painter, IGameTexts texts, Pointer pointer)
        {
            this.painter = painter;
            this.texts = texts;
            this.pointer = pointer;
        }

        public void Paint(List<Cutout> to, OpenShop shop, ShopControls controls)
        {
            PaintSquare(to, 0, SQUARE);
            for (int left = SQUARE; left < LAST_SQUARE; left += SQUARE)
            {
                PaintSquare(to, left, 2 * SQUARE);
            }

            PaintSquare(to, LAST_SQUARE, 0);
            IFont font = painter.Font(FONT);
            font?.Line(
                to, Text(shop, controls), TEXT_LEFT, TEXT_TOP + (SQUARE - font.Height) / 2, ShopColors.YELLOW);
        }

        private void PaintSquare(List<Cutout> to, int left, int topInPicture) => painter.Part(
            to, PICTURE, new Vector2(left, TOP), new Vector2(SQUARE, topInPicture), new Vector2(SQUARE, SQUARE));

        private string Text(OpenShop shop, ShopControls controls)
        {
            string pointedAt = shop.Slide.IsUnderway
                ? null
                : controls.Help ?? shop.Faces.Help((int)pointer.Place.X, (int)pointer.Place.Y);
            return pointedAt ?? texts.Text(shop.Shown.IsSelling ? "ChooseItemsToSell" : "ChooseItemsToBuy");
        }
    }
}
