using System;
using System.Globalization;
using System.IO;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>A place in a row of words: its three numbers with blanks between them, each a whole one.</summary>
    internal static class PlaceWords
    {
        /// <summary>One of the numbers. One that is not whole is read, too.</summary>
        /// <exception cref="InvalidDataException">It is no number, or without an end.</exception>
        public static float Read(string word)
        {
            FormatGuard.Require(
                double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                && !double.IsNaN(number) && !double.IsInfinity(number),
                "A place in the save has something that is no number.");
            return (float)number;
        }

        public static string Write(Vector3 place) => $"{Whole(place.X)} {Whole(place.Y)} {Whole(place.Z)}";

        // What is no number, or without an end, is as good as 0.
        private static string Whole(float number)
        {
            double rounded = float.IsNaN(number) || float.IsInfinity(number) ? 0.0 : Math.Round((double)number);
            return Words.CutOff(rounded).ToString(CultureInfo.InvariantCulture);
        }
    }
}
