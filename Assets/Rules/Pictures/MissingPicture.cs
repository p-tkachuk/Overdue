using Overdue.Files;

namespace Overdue.Pictures
{
    /// <summary>What is shown in place of a picture that is missing or broken.</summary>
    internal static class MissingPicture
    {
        private const string TABLE = "MissingPicture";
        private const int SIDE = 16;
        private const int COLOR_SIZE = 3;

        // For a copy without the table: squares that nobody can overlook.
        private const int SQUARE_SIDE = 4;

        public static Picture Create(IGameTexts texts)
        {
            byte[] table = texts.Table(TABLE);
            byte[] colors = table.Length == SIDE * SIDE * COLOR_SIZE ? table : Squares();
            var pixels = new byte[SIDE * SIDE * Picture.PIXEL_SIZE];
            for (int pixel = 0; pixel < SIDE * SIDE; pixel++)
            {
                int color = pixel * COLOR_SIZE;
                Pixel.Put(pixels, pixel * Picture.PIXEL_SIZE, colors[color], colors[color + 1], colors[color + 2]);
            }

            return new Picture(SIDE, SIDE, pixels, false);
        }

        // Magenta and black by turns, magenta in the top left corner.
        private static byte[] Squares()
        {
            var colors = new byte[SIDE * SIDE * COLOR_SIZE];
            for (int pixel = 0; pixel < SIDE * SIDE; pixel++)
            {
                int square = pixel % SIDE / SQUARE_SIDE + pixel / SIDE / SQUARE_SIDE;
                if (square % 2 == 0)
                {
                    colors[pixel * COLOR_SIZE] = byte.MaxValue;
                    colors[pixel * COLOR_SIZE + 2] = byte.MaxValue;
                }
            }

            return colors;
        }
    }
}
