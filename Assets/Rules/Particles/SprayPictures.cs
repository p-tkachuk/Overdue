using System;
using System.Globalization;
using Overdue.Basics;

namespace Overdue.Particles
{
    /// <summary>The names of the pictures that sprays show, by number. It never changes.</summary>
    internal sealed class SprayPictures
    {
        // What the last name has before its ending. It stands for all that follow.
        private const string FIRST_OF_MANY = "00";

        private readonly string[] names;

        /// <param name="table">Names, each ended by one zero byte or more.</param>
        public SprayPictures(byte[] table)
        {
            names = GameText.ENCODING.GetString(table).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <returns>Null when there is none with this number.</returns>
        public string NameOf(int number)
        {
            if (number < names.Length)
            {
                return names[number];
            }

            string last = names.Length > 0 ? names[names.Length - 1] : string.Empty;
            int at = last.LastIndexOf('.') - FIRST_OF_MANY.Length;
            if (at < 0 || string.CompareOrdinal(last, at, FIRST_OF_MANY, 0, FIRST_OF_MANY.Length) != 0)
            {
                return null;
            }

            string further = (number - names.Length + 1).ToString(FIRST_OF_MANY, CultureInfo.InvariantCulture);
            return last.Substring(0, at) + further + last.Substring(at + FIRST_OF_MANY.Length);
        }
    }
}
