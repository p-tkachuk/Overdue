using System;
using System.Collections.Generic;
using System.Globalization;

namespace Overdue.Maps
{
    /// <summary>What the things of a map write about themselves.</summary>
    internal static class ThingWords
    {
        private const string CLASS = "classname";

        // A thing names its body by this and the body's number.
        private const string MODEL = "model";
        private const string BODY_MARK = "*";

        /// <summary>What a thing says under a key; nothing when it does not have it.</summary>
        public static string Get(IReadOnlyDictionary<string, string> thing, string key) =>
            thing.TryGetValue(key, out string value) ? value : "";

        /// <summary>Whether a thing is of a class and has a body.</summary>
        /// <param name="body">The index of the body, which the map need not have.</param>
        public static bool HasBody(IReadOnlyDictionary<string, string> thing, string ofClass, out int body)
        {
            body = 0;
            string model = Get(thing, MODEL);
            return Get(thing, CLASS) == ofClass
                && model.StartsWith(BODY_MARK, StringComparison.Ordinal)
                && int.TryParse(
                    model.Substring(BODY_MARK.Length), NumberStyles.None, CultureInfo.InvariantCulture, out body);
        }
    }
}
