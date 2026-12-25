using System;
using System.Collections.Generic;
using System.Globalization;

namespace Overdue.Sounds
{
    /// <summary>A file of lips: which channel of a mouth is opened when.</summary>
    internal sealed class Lips
    {
        private const double SECONDS_OF_MOMENT = 0.033;
        private const char BETWEEN = ',';
        private const string COLUMN = "Mouth";

        // What a line says for the mouth that is kept shut, and the letters for those that are open.
        private const string CLOSED = "closed";
        private const int CLOSED_CHANNEL = 9;
        private const char FIRST = 'a';
        private const char LAST = 'i';

        private static readonly char[] ENDS_OF_LINES = { '\r', '\n' };

        private Lips(IReadOnlyList<Moment> moments, double seconds)
        {
            Moments = moments;
            Seconds = seconds;
        }

        /// <summary>When something is opened, in the order of the lines. The others say nothing new.</summary>
        public IReadOnlyList<Moment> Moments { get; }

        /// <summary>When the mouth is done.</summary>
        public double Seconds { get; }

        /// <returns>Null for a text that has nothing for a mouth.</returns>
        public static Lips Read(string text)
        {
            string[] lines = text.Split(ENDS_OF_LINES, StringSplitOptions.RemoveEmptyEntries);
            int column = lines.Length == 0 ? -1 : Array.FindIndex(lines[0].Split(BETWEEN), IsColumn);
            if (column < 0)
            {
                return null;
            }

            var moments = new List<Moment>();
            double last = -1.0;
            for (int index = 1; index < lines.Length; index++)
            {
                string[] words = lines[index].Split(BETWEEN);
                if (words.Length < 2 || !TryNumber(words[0], out double number))
                {
                    continue;
                }

                last = number;
                int channel = column < words.Length ? ChannelOf(words[column].Trim()) : -1;
                if (channel >= 0)
                {
                    moments.Add(new Moment(number * SECONDS_OF_MOMENT, channel));
                }
            }

            return last < 0.0 ? null : new Lips(moments, (last + 1.0) * SECONDS_OF_MOMENT);
        }

        private static bool IsColumn(string name) =>
            string.Equals(name.Trim(), COLUMN, StringComparison.OrdinalIgnoreCase);

        private static bool TryNumber(string word, out double number) =>
            double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
            && number >= 0.0 && !double.IsInfinity(number);

        // -1 for what opens nothing.
        private static int ChannelOf(string value)
        {
            if (string.Equals(value, CLOSED, StringComparison.OrdinalIgnoreCase))
            {
                return CLOSED_CHANNEL;
            }

            char letter = value.Length == 1 ? char.ToLowerInvariant(value[0]) : default;
            return letter >= FIRST && letter <= LAST ? letter - FIRST : -1;
        }

        /// <summary>A moment in which the mouth does something new.</summary>
        internal readonly struct Moment
        {
            public Moment(double seconds, int channel)
            {
                Seconds = seconds;
                Channel = channel;
            }

            /// <summary>Since the voice began.</summary>
            public double Seconds { get; }

            /// <summary>What is opened, while all else of the mouth shuts.</summary>
            public int Channel { get; }
        }
    }
}
