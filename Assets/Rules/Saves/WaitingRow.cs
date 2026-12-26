using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using Overdue.Basics;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// The row of words that a save has for a party that waits: its number, the names of its members, and its place if
    /// that is known. Where the names end is seen by how the next word begins.
    /// </summary>
    internal static class WaitingRow
    {
        private const char BLANK = ' ';
        private const char MINUS = '-';

        // How many numbers a place has.
        private const int AXES = 3;

        /// <exception cref="InvalidDataException">It has no number, or its place is none.</exception>
        public static WaitingParty Read(string row)
        {
            string[] words = row.Split(BLANK, StringSplitOptions.RemoveEmptyEntries);
            int number = 0;
            FormatGuard.Require(
                words.Length > 0 && int.TryParse(
                    words[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number),
                "A party that waits in the save has no number.");
            var party = new WaitingParty(number);
            foreach (string name in words.Skip(1).TakeWhile(word => !BeginsPlace(word)))
            {
                party.Members.Add(name);
            }

            float[] place = words.Skip(1 + party.Members.Count).Select(PlaceWords.Read).ToArray();
            if (place.Length > 0)
            {
                FormatGuard.Require(place.Length == AXES, "A party that waits in the save has a place that is none.");
                party.Place = new Vector3(place[0], place[1], place[2]);
            }

            return party;
        }

        /// <summary>The row, in which names are left out that nobody could read again.</summary>
        public static string Write(WaitingParty party)
        {
            var words = new List<string> { party.Number.ToString(CultureInfo.InvariantCulture) };
            words.AddRange(party.Members.Select(SavedName.InLettersOfFile).Where(IsName));
            if (party.Place is Vector3 place)
            {
                words.Add(PlaceWords.Write(place));
            }

            return string.Join(BLANK.ToString(), words);
        }

        private static bool IsName(string word) => word.Length > 0 && word.IndexOf(BLANK) < 0 && !BeginsPlace(word);

        private static bool BeginsPlace(string word) => word[0] == MINUS || (word[0] >= '0' && word[0] <= '9');
    }
}
