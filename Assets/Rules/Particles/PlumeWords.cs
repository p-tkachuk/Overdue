using System;
using System.Collections.Generic;
using Overdue.Basics;
using Overdue.Levels;

namespace Overdue.Particles
{
    /// <summary>Reads which plumes the map writes about an entity.</summary>
    internal static class PlumeWords
    {
        private const string SIMPLE_KEY = "npsimple";
        private const string KEY = "np";
        private const string KEY_BEGINNING = "np_";
        private const string NO_SPOT = "null";
        private const char SEPARATOR = ',';
        private const int NUMBER_OF_SIMPLE = 65536;

        // Where the fields of the longer kind stand. The others say nothing.
        private const int NUMBER_AT = 0;
        private const int SPOT_AT = 2;
        private const int SCRIPT_AT = 4;

        public static List<Plume> Read(Entity entity)
        {
            var plumes = new List<Plume>();
            if (entity.Words == null)
            {
                return plumes;
            }

            foreach (KeyValuePair<string, string> word in entity.Words)
            {
                if (string.Equals(word.Key, SIMPLE_KEY, StringComparison.OrdinalIgnoreCase))
                {
                    plumes.Add(new Plume(word.Value, null, NUMBER_OF_SIMPLE));
                }
                else if (string.Equals(word.Key, KEY, StringComparison.OrdinalIgnoreCase)
                    || word.Key.StartsWith(KEY_BEGINNING, StringComparison.OrdinalIgnoreCase))
                {
                    AddLonger(word.Value.Split(SEPARATOR), plumes);
                }
            }

            return plumes;
        }

        private static void AddLonger(string[] fields, List<Plume> plumes)
        {
            if (fields.Length <= SCRIPT_AT)
            {
                return;
            }

            string spot = fields[SPOT_AT].Trim();
            bool hasSpot = spot.Length > 0 && !string.Equals(spot, NO_SPOT, StringComparison.OrdinalIgnoreCase);
            var number = (int)Math.Clamp(LeadingNumber.Of(fields[NUMBER_AT]), int.MinValue, int.MaxValue);
            plumes.Add(new Plume(fields[SCRIPT_AT].Trim(), hasSpot ? spot : null, number));
        }
    }
}
