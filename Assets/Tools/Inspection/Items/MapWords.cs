using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Tools.Inspection
{
    /// <summary>Reads what a map writes about a thing. What is not there is empty, and a number then 0.</summary>
    internal static class MapWords
    {
        public const string CLASS = "classname";
        public const string NAME = "targetname";
        public const string PLACE = "origin";
        public const string ANGLES = "angles";
        public const string YAW = "angle";
        public const string MODEL = "model";
        public const string FLAGS = "spawnflags";
        public const string CONDITION = "spawncondition";
        public const string SEQUENCE = "sequence";
        public const string SKILL_SEQUENCE = "wsequence";
        public const string COMMAND = "command";
        public const string TOUCH_COMMAND = "touchconsole";
        public const string MESSAGE = "message";
        public const string EXIT_MAP = "map";
        public const string TARGET = "target";

        public static string Text(this IReadOnlyDictionary<string, string> words, string key) =>
            words != null && words.TryGetValue(key, out string text) && text != null ? text : string.Empty;

        public static bool Has(this IReadOnlyDictionary<string, string> words, string key) => words.Text(key).Length > 0;

        public static float Number(this IReadOnlyDictionary<string, string> words, string key)
        {
            var number = (float)LeadingNumber.Of(words.Text(key));
            return float.IsNaN(number) || float.IsInfinity(number) ? 0f : number;
        }

        public static bool HasFlag(this IReadOnlyDictionary<string, string> words, int flag) =>
            ((int)words.Number(FLAGS) & flag) != 0;

        /// <summary>Three numbers with blanks between them.</summary>
        public static Vector3 Three(this IReadOnlyDictionary<string, string> words, string key)
        {
            float[] numbers = words.Text(key).Split((char[])null, StringSplitOptions.RemoveEmptyEntries)
                .Select(word => (float)LeadingNumber.Of(word)).ToArray();
            return numbers.Length < 3 ? Vector3.Zero : new Vector3(numbers[0], numbers[1], numbers[2]);
        }

        /// <summary>How a thing is turned: maps write either all three angles or only the yaw.</summary>
        public static Vector3 Turned(this IReadOnlyDictionary<string, string> words) =>
            words.Has(ANGLES) ? words.Three(ANGLES) : new Vector3(0f, words.Number(YAW), 0f);

        /// <summary>The index of the map's body that a thing is; 0 for none.</summary>
        public static int Body(this IReadOnlyDictionary<string, string> words)
        {
            string model = words.Text(MODEL);
            return model.StartsWith("*", StringComparison.Ordinal) ? (int)LeadingNumber.Of(model.Substring(1)) : 0;
        }

        /// <summary>The name of its class in small letters.</summary>
        public static string ClassName(this IReadOnlyDictionary<string, string> words) =>
            words.Text(CLASS).ToLowerInvariant();
    }
}
