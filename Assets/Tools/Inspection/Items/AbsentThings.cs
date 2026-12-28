using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Tools.Inspection
{
    /// <summary>What a map writes about that is not in the level as it is now.</summary>
    internal static class AbsentThings
    {
        /// <summary>
        /// The things of the map that no entity of the level was made of, but for the world, in the map's order. Things
        /// that are not to be told apart, by class, place and model, are counted.
        /// </summary>
        public static IEnumerable<IReadOnlyDictionary<string, string>> Of(Level level)
        {
            // Most entities have the very words of the map; some have a copy with a few changes.
            var used = new HashSet<object>(level.Entities.Select(entity => (object)entity.Words));
            var ofMap = new HashSet<object>(level.Map.Things);
            Dictionary<(string, string, string), int> copies = level.Entities
                .Where(entity => entity.Words != null && !ofMap.Contains(entity.Words))
                .GroupBy(entity => KeyOf(entity.Words)).ToDictionary(group => group.Key, group => group.Count());
            foreach (IReadOnlyDictionary<string, string> thing in level.Map.Things.Skip(1))
            {
                if (used.Contains(thing))
                {
                    continue;
                }

                (string, string, string) key = KeyOf(thing);
                if (copies.TryGetValue(key, out int left) && left > 0)
                {
                    copies[key] = left - 1;
                    continue;
                }

                yield return thing;
            }
        }

        private static (string, string, string) KeyOf(IReadOnlyDictionary<string, string> words) =>
            (words.ClassName(), words.Text(MapWords.PLACE), words.Text(MapWords.MODEL));
    }
}
