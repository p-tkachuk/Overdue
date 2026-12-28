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

        // Null for nowhere, and then so is the other.
        private Journey first;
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

            Ask(new Journey(mapName) { Start = NullIfEmpty(start), IsBetweenScenes = isBetweenScenes }, null);
            return true;
        }

        /// <param name="entry">Null or empty for none. It does not count for the save of a story alone.</param>
        /// <param name="scene">The scene that is watched with it; null for none.</param>
        /// <returns>
        /// False for a story alone whose line leads into no map. True also when another journey came first.
        /// </returns>
        public bool AskForSave(ISave save, string entry, SeenScene scene)
        {
            if (save.Line == null)
            {
                Ask(new Journey(save) { Entry = NullIfEmpty(entry) }, scene);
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
                scene);
            return true;
        }

        /// <summary>Gives the journey that counts and forgets it; null for none.</summary>
        /// <param name="scene">The scene that is watched with it; null for none.</param>
        public Journey Take(out SeenScene scene)
        {
            Journey journey = first;
            scene = watched;
            first = null;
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

        private void Ask(Journey journey, SeenScene scene)
        {
            if (first == null)
            {
                first = journey;
                watched = scene;
            }
        }

        private static string NullIfEmpty(string text) => string.IsNullOrEmpty(text) ? null : text;
    }
}
