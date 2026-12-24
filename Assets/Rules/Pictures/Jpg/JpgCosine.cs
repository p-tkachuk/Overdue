using System;

namespace Overdue.Pictures
{
    /// <summary>
    /// Turns the waves of a JPG's blocks into brightness. This is the usual way with 12 multiplications, by Loeffler,
    /// Ligtenberg and Moschytz, in whole numbers with 13 bits behind the point, so that pictures look as in other
    /// programs to the last bit.
    /// </summary>
    internal static class JpgCosine
    {
        // How many bits behind the point the factors have, and how many are kept between the columns and the rows.
        private const int FACTOR_BITS = 13;
        private const int KEPT_BITS = 2;

        // Columns and rows together make everything 8 times as large.
        private const int GROWTH_BITS = 3;

        private const int COLUMN_SHIFT = FACTOR_BITS - KEPT_BITS;
        private const int ROW_SHIFT = FACTOR_BITS + KEPT_BITS + GROWTH_BITS;

        // Means are stored as differences from the middle brightness.
        private const int MIDDLE = 128;

        // Cosines of so many sixteenths of a half turn, and the root of 2, as part of each factor.
        private const double COS_1 = 0.98078528040323045;
        private const double COS_2 = 0.92387953251128676;
        private const double COS_3 = 0.83146961230254524;
        private const double COS_5 = 0.55557023301960222;
        private const double COS_6 = 0.38268343236508977;
        private const double COS_7 = 0.19509032201612827;
        private const double SCALE = 1.4142135623730951 * (1 << FACTOR_BITS);
        private const double HALF = 0.5;

        private const int EVEN_BOTH = (int)(COS_6 * SCALE + HALF);
        private const int EVEN_2 = (int)((COS_2 - COS_6) * SCALE + HALF);
        private const int EVEN_6 = (int)((COS_2 + COS_6) * SCALE + HALF);

        private const int ODD_ALL = (int)(COS_3 * SCALE + HALF);
        private const int ODD_7 = (int)((COS_3 + COS_5 - COS_1 - COS_7) * SCALE + HALF);
        private const int ODD_5 = (int)((COS_1 + COS_3 - COS_5 + COS_7) * SCALE + HALF);
        private const int ODD_3 = (int)((COS_1 + COS_3 + COS_5 - COS_7) * SCALE + HALF);
        private const int ODD_1 = (int)((COS_1 + COS_3 - COS_5 - COS_7) * SCALE + HALF);
        private const int ODD_1_7 = (int)((COS_3 - COS_7) * SCALE + HALF);
        private const int ODD_3_5 = (int)((COS_1 + COS_3) * SCALE + HALF);
        private const int ODD_3_7 = (int)((COS_3 + COS_5) * SCALE + HALF);
        private const int ODD_1_5 = (int)((COS_3 - COS_5) * SCALE + HALF);

        /// <summary>Writes the brightness of a colour into every fourth byte, from its place in a pixel on.</summary>
        public static void Write(JpgComponent component, byte[] pixels, int place, int width, int height)
        {
            var block = new int[JpgBlock.SIZE];
            for (int top = 0; top < height; top += JpgBlock.SIDE)
            {
                for (int left = 0; left < width; left += JpgBlock.SIDE)
                {
                    int number = top / JpgBlock.SIDE * component.BlocksWide + left / JpgBlock.SIDE;
                    Transform(component, number * JpgBlock.SIZE, block);
                    int target = (top * width + left) * Picture.PIXEL_SIZE + place;
                    int rows = Math.Min(JpgBlock.SIDE, height - top);
                    int columns = Math.Min(JpgBlock.SIDE, width - left);
                    Put(block, pixels, target, width * Picture.PIXEL_SIZE, rows, columns);
                }
            }
        }

        private static void Put(int[] block, byte[] pixels, int target, int rowSize, int rows, int columns)
        {
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    int value = block[row * JpgBlock.SIDE + column] + MIDDLE;
                    pixels[target + row * rowSize + column * Picture.PIXEL_SIZE] =
                        (byte)Math.Clamp(value, 0, byte.MaxValue);
                }
            }
        }

        private static void Transform(JpgComponent component, int start, int[] block)
        {
            for (int place = 0; place < JpgBlock.SIZE; place++)
            {
                block[place] = component.Waves[start + place] * component.Steps[place];
            }

            for (int column = 0; column < JpgBlock.SIDE; column++)
            {
                TransformLine(block, column, JpgBlock.SIDE, COLUMN_SHIFT);
            }

            for (int row = 0; row < JpgBlock.SIDE; row++)
            {
                TransformLine(block, row * JpgBlock.SIDE, 1, ROW_SHIFT);
            }
        }

        // Eight waves of a column or a row become eight values. The names tell which waves are in a sum.
        private static void TransformLine(int[] block, int start, int step, int shift)
        {
            int at1 = start + step;
            int at2 = at1 + step;
            int at3 = at2 + step;
            int at4 = at3 + step;
            int at5 = at4 + step;
            int at6 = at5 + step;
            int at7 = at6 + step;
            int rounding = 1 << (shift - 1);
            int mean = (block[start] << FACTOR_BITS) + rounding;
            int wave1 = block[at1];
            int wave2 = block[at2];
            int wave3 = block[at3];
            int wave4 = block[at4] << FACTOR_BITS;
            int wave5 = block[at5];
            int wave6 = block[at6];
            int wave7 = block[at7];

            int both = (wave2 + wave6) * EVEN_BOTH;
            int outer = both + wave2 * EVEN_2;
            int inner = both - wave6 * EVEN_6;
            int even0 = mean + wave4 + outer;
            int even1 = mean - wave4 + inner;
            int even2 = mean - wave4 - inner;
            int even3 = mean + wave4 - outer;

            int all = (wave1 + wave3 + wave5 + wave7) * ODD_ALL;
            int sum17 = (wave1 + wave7) * ODD_1_7;
            int sum35 = (wave3 + wave5) * ODD_3_5;
            int sum37 = all - (wave3 + wave7) * ODD_3_7;
            int sum15 = all - (wave1 + wave5) * ODD_1_5;
            int odd0 = wave1 * ODD_1 - sum17 + sum15;
            int odd1 = wave3 * ODD_3 - sum35 + sum37;
            int odd2 = wave5 * ODD_5 - sum35 + sum15;
            int odd3 = wave7 * ODD_7 - sum17 + sum37;

            block[start] = (even0 + odd0) >> shift;
            block[at1] = (even1 + odd1) >> shift;
            block[at2] = (even2 + odd2) >> shift;
            block[at3] = (even3 + odd3) >> shift;
            block[at4] = (even3 - odd3) >> shift;
            block[at5] = (even2 - odd2) >> shift;
            block[at6] = (even1 - odd1) >> shift;
            block[at7] = (even0 - odd0) >> shift;
        }
    }
}
