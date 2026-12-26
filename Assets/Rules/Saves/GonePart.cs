using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Basics;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// What is gone for good: a block for each, with a row of letters in it. The number of the map comes first, then
    /// two words in quotes, a value and its key, and then a place, all with blanks between.
    /// </summary>
    internal sealed class GonePart : IStoryPart
    {
        // Stands for both words when it goes by the place.
        private const string NO_WORD = "!";

        private const char QUOTE = '"';
        private const string INSTEAD_OF_QUOTE = "'";

        // What the quotes cut a row into: the map, the value, a blank, the key, and the three numbers of the place.
        private const int STRETCHES = 5;
        private const int VALUE = 1;
        private const int BETWEEN = 2;
        private const int KEY = 3;
        private const int PLACE = 4;
        private const int NUMBERS = 3;

        public (uint Module, uint Kind) Kind => BlockKinds.GONE;

        public Action<Story> Read(IReadOnlyList<Piece> contents)
        {
            // What went last stands first. Nobody changes one, so all stories can have the same.
            GoneThings[] all = contents.Select(content => Read(content.EndedText())).Reverse().ToArray();
            return story =>
            {
                foreach (GoneThings gone in all)
                {
                    story.Gone.All.Add(gone);
                }
            };
        }

        public IEnumerable<byte[]> Write(Story story) =>
            story.Gone.All.Reverse().Select(gone => new BlockBuilder().Ended(RowOf(gone)).ToArray());

        private static GoneThings Read(string row)
        {
            string[] stretches = row.Split(QUOTE);
            FormatGuard.Require(
                stretches.Length == STRETCHES && string.IsNullOrWhiteSpace(stretches[BETWEEN]),
                "What is gone in the save has not its two words.");
            FormatGuard.Require(
                uint.TryParse(
                    stretches[0].Trim(), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint map),
                "What is gone in the save is gone from no map.");
            float[] place = stretches[PLACE].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Number).ToArray();
            FormatGuard.Require(place.Length == NUMBERS, "What is gone in the save has no place.");
            return stretches[VALUE] == NO_WORD && stretches[KEY] == NO_WORD
                ? new GoneThings(map, new Vector3(place[0], place[1], place[2]))
                : new GoneThings(map, stretches[KEY], stretches[VALUE]);
        }

        private static float Number(string text)
        {
            FormatGuard.Require(
                double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                && !double.IsNaN(number) && !double.IsInfinity(number),
                "What is gone in the save has a place that is no number.");
            return (float)number;
        }

        private static string RowOf(GoneThings gone)
        {
            string map = gone.Map.ToString("x", CultureInfo.InvariantCulture);
            return gone.Key == null
                ? $"{map} \"{NO_WORD}\" \"{NO_WORD}\" {Whole(gone.Place.X)} {Whole(gone.Place.Y)} {Whole(gone.Place.Z)}"
                : $"{map} \"{Word(gone.Value)}\" \"{Word(gone.Key)}\" 0 0 0";
        }

        private static string Whole(float number)
        {
            double rounded = float.IsNaN(number) ? 0.0 : Math.Round((double)number);
            return ((int)Math.Clamp(rounded, int.MinValue, int.MaxValue)).ToString(CultureInfo.InvariantCulture);
        }

        // As it can stand between two quotes. It is made of a file's letters first, as others can become quotes there.
        private static string Word(string word) =>
            GameText.ENCODING.GetString(GameText.ENCODING.GetBytes(word ?? string.Empty))
                .Replace(QUOTE.ToString(), INSTEAD_OF_QUOTE).Replace("\0", string.Empty);
    }
}
