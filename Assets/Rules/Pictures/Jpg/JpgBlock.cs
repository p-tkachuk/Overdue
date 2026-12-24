namespace Overdue.Pictures
{
    /// <summary>A JPG keeps its colours in blocks of 8 by 8 pixels, each as 64 waves from coarse to fine.</summary>
    internal static class JpgBlock
    {
        public const int SIDE = 8;
        public const int SIZE = SIDE * SIDE;

        // The place in the block, row by row, of each wave in the order of the file.
        private static readonly byte[] PLACES = Walk();

        public static int Place(int wave) => PLACES[wave];

        // From the top left corner along the slanting lines, up and down by turns.
        private static byte[] Walk()
        {
            const int last = SIDE - 1;
            var places = new byte[SIZE];
            int row = 0;
            int column = 0;
            for (int wave = 0; wave < SIZE; wave++)
            {
                places[wave] = (byte)(row * SIDE + column);
                bool isUpward = (row + column) % 2 == 0;
                int across = isUpward ? column : row;
                int along = isUpward ? row : column;
                if (across == last)
                {
                    along++;
                }
                else
                {
                    across++;
                    along = along > 0 ? along - 1 : 0;
                }

                row = isUpward ? along : across;
                column = isUpward ? across : along;
            }

            return places;
        }
    }
}
