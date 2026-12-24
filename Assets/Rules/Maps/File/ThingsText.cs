using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Overdue.Maps
{
    /// <summary>
    /// Reads what a map writes about its things: a text of <c>{ "key" "value" "key" "value" }</c>, one block for each.
    /// </summary>
    internal static class ThingsText
    {
        private static readonly Regex WORD = new Regex("[{}]|\"([^\"]*)\"", RegexOptions.Compiled);

        /// <summary>Of a key that is there twice in one block, the last value counts.</summary>
        public static IReadOnlyList<IReadOnlyDictionary<string, string>> Read(string text)
        {
            var things = new List<IReadOnlyDictionary<string, string>>();
            Dictionary<string, string> thing = null;
            string key = null;
            foreach (Match word in WORD.Matches(text))
            {
                if (word.Value == "{")
                {
                    thing = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    key = null;
                }
                else if (word.Value == "}")
                {
                    if (thing != null)
                    {
                        things.Add(thing);
                    }

                    thing = null;
                }
                else if (thing != null && key == null)
                {
                    key = word.Groups[1].Value;
                }
                else if (thing != null)
                {
                    thing[key] = word.Groups[1].Value;
                    key = null;
                }
            }

            return things;
        }
    }
}
