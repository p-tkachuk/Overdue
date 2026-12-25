namespace Overdue.Saves
{
    /// <summary>The number by which a save tells that its map is the same.</summary>
    internal static class MapNumber
    {
        private const int STEP = 31;

        /// <param name="text">What the map writes about its things.</param>
        public static int Of(string text)
        {
            int number = 0;
            for (int index = 0; index < text.Length - 1; index++)
            {
                // A letter has one byte, which counts with a sign.
                number = unchecked((number + (sbyte)text[index]) * STEP);
            }

            return number;
        }
    }
}
