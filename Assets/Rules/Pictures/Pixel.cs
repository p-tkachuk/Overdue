namespace Overdue.Pictures
{
    /// <summary>The four bytes of a pixel in <see cref="Picture.Pixels"/>: red, green, blue and alpha.</summary>
    internal static class Pixel
    {
        public const int ALPHA = 3;

        /// <summary>Writes a pixel that nothing is seen through.</summary>
        public static void Put(byte[] pixels, int target, byte red, byte green, byte blue)
        {
            pixels[target] = red;
            pixels[target + 1] = green;
            pixels[target + 2] = blue;
            pixels[target + ALPHA] = byte.MaxValue;
        }
    }
}
