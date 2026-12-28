using System;
using System.Linq;
using Overdue.Maps;
using Overdue.Saves;

namespace Overdue.Flow
{
    /// <summary>Where the player goes next: the first journey that is asked for counts until it is taken.</summary>
    internal sealed class NextJourney
    {
        private readonly IMaps maps;
        private readonly Action<string> setsOut;
        private readonly Action<string> log;

        // Null for nowhere, and then so are the others.
        private Journey first;
        private FoundSave found;
        private SeenScene watched;

        /// <param name="setsOut">
        /// Gets the line that leads into a map before a journey there is asked for, if that is to be the first.
        /// </param>
        public NextJourney(IMaps maps, Action<string> setsOut, Action<string> log)
        {
            this.maps = maps;
            this.setsOut = setsOut;
            this.log = log;
        }

        /// <summary>Whether a journey is asked for that nobody has taken yet.</summary>
        public bool IsAsked => first != null;

        /// <param name="line">What the player could type to go there.</param>
        /// <param name="start">Null or empty for the usual one.</param>
        /// <returns>Whether there is such a map, also when another journey came first.</returns>
        public bool AskForMap(string line, string mapName, string start, bool isBetweenScenes)
        {
            if (!IsThere(mapName))
            {
                return false;
            }

            if (!IsAsked)
            {
                setsOut(line);
            }

            Ask(new Journey(mapName) { Start = NullIfEmpty(start), IsBetweenScenes = isBetweenScenes }, null, null);
            return true;
        }

        /// <param name="entry">Null or empty for none. It does not count for the save of a story alone.</param>
        /// <param name="scene">The scene that is watched with it; null for none.</param>
        /// <returns>
        /// False for a story alone whose line leads into no map. True also when another journey came first.
        /// </returns>
        public bool AskForSave(FoundSave foundSave, string entry, SeenScene scene)
        {
            ISave save = foundSave.Save;
            if (save.Line == null)
            {
                Ask(new Journey(save) { Entry = NullIfEmpty(entry) }, foundSave, scene);
                return true;
            }

            if (!MapWords.TryRead(save.Line, out MapWords words))
            {
                log($"The line \"{save.Line}\" of a save leads nowhere.");
                return false;
            }

            if (!IsThere(words.MapName))
            {
                return false;
            }

            Ask(
                new Journey(save, words.MapName) { Start = words.Start, IsBetweenScenes = words.IsBetweenScenes },
                foundSave, scene);
            return true;
        }

        /// <summary>Gives the journey that counts and forgets it; null for none.</summary>
        /// <param name="save">The save that it goes on with; null for none.</param>
        /// <param name="scene">The scene that is watched with it; null for none.</param>
        public Journey Take(out FoundSave save, out SeenScene scene)
        {
            Journey journey = first;
            save = found;
            scene = watched;
            first = null;
            found = null;
            watched = null;
            return journey;
        }

        private bool IsThere(string mapName)
        {
            bool isThere = maps.Names.Contains(mapName, StringComparer.OrdinalIgnoreCase);
            if (!isThere)
            {
                log($"There is no map \"{mapName}\" to go to.");
            }

            return isThere;
        }

        private void Ask(Journey journey, FoundSave save, SeenScene scene)
        {
            if (first == null)
            {
                first = journey;
                found = save;
                watched = scene;
            }
        }

        private static string NullIfEmpty(string text) => string.IsNullOrEmpty(text) ? null : text;
    }
}
