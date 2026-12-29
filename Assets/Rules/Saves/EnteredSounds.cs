using System.Collections.Generic;
using System.Linq;
using Overdue.Maps;

namespace Overdue.Saves
{
    /// <summary>
    /// The sounds of a map in the order in which the first program meets them as it loads the map. By that it numbers
    /// them, whatever a save says, and so the save has to give them the same numbers.
    /// </summary>
    internal static class EnteredSounds
    {
        // Whoever has this bit among its flags is heard from the beginning, whatever its class makes of the bit.
        private const int IS_HEARD_AT_FIRST = 0x1;

        private const char SEPARATOR = '/';
        private const char SEPARATOR_OF_MAPS = '\\';

        /// <summary>Each once. They are other ones as soon as one letter is another one, or in another case.</summary>
        public static IReadOnlyList<string> Of(IMap map) => map.Things.SelectMany(NamesOf)
            .Select(name => name.Replace(SEPARATOR_OF_MAPS, SEPARATOR)).Where(name => name.Length > 0).Distinct()
            .ToArray();

        private static IEnumerable<string> NamesOf(IReadOnlyDictionary<string, string> thing)
        {
            string sound = thing.Find(WordKeys.SOUND);
            IEnumerable<string> names = NamesOfClass(thing, sound);
            return (thing.Whole(WordKeys.FLAGS) & IS_HEARD_AT_FIRST) != 0 ? names.Append(sound) : names;
        }

        private static IEnumerable<string> NamesOfClass(IReadOnlyDictionary<string, string> thing, string sound)
        {
            bool isHeard = thing.Whole(WordKeys.SOUNDS_OF_WAY) != WordKeys.NO_SOUNDS_OF_WAY;
            return thing.Find(WordKeys.CLASS).ToLowerInvariant() switch
            {
                Classes.SPEAKER => new[] { sound },
                Classes.LIFT => NewSounds.NamesIn(sound),
                Classes.TRAIN when isHeard => NewSounds.NamesIn(sound),
                Classes.DOOR when isHeard => NamesOfDoor(thing, sound),
                Classes.TURNING_DOOR when isHeard => NamesOfDoor(thing, sound),
                _ => Enumerable.Empty<string>(),
            };
        }

        private static IEnumerable<string> NamesOfDoor(IReadOnlyDictionary<string, string> thing, string sound) =>
            NewSounds.NamesIn(sound).Concat(NewSounds.NamesIn(thing.Find(WordKeys.OTHER_SOUND)));
    }
}
