using System;
using System.Numerics;
using Overdue.Basics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Reads what the map writes about a thing.</summary>
    internal static class Wording
    {
        private const string FLAGS = "spawnflags";
        private const int AXES = 3;

        /// <summary>What stands under a key; empty when it is missing.</summary>
        public static string TextOf(Entity entity, string key) =>
            entity.Words != null && entity.Words.TryGetValue(key, out string text) && text != null
                ? text
                : string.Empty;

        /// <summary>The number that a word begins with; 0 when it is missing or begins with none.</summary>
        public static double NumberOf(Entity entity, string key) => LeadingNumber.Of(TextOf(entity, key));

        /// <summary>The same, with what counts in place of 0.</summary>
        public static double NumberOf(Entity entity, string key, double usual)
        {
            double number = NumberOf(entity, key);
            return number == 0 ? usual : number;
        }

        /// <summary>Whether the map sets a flag.</summary>
        public static bool HasFlag(Entity entity, int flag) => ((long)NumberOf(entity, FLAGS) & flag) != 0;

        /// <summary>A place, which is written as three numbers with spaces between them.</summary>
        public static Vector3 PlaceOf(Entity entity, string key)
        {
            string[] parts = TextOf(entity, key).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            Span<float> numbers = stackalloc float[AXES];
            numbers.Clear();
            for (int axis = 0; axis < AXES && axis < parts.Length; axis++)
            {
                numbers[axis] = (float)LeadingNumber.Of(parts[axis]);
            }

            return new Vector3(numbers[0], numbers[1], numbers[2]);
        }

        /// <summary>Whether two names mean the same. An empty one means nothing.</summary>
        public static bool IsSameName(string name, string other) =>
            !string.IsNullOrEmpty(name) && string.Equals(name, other, StringComparison.OrdinalIgnoreCase);
    }
}
