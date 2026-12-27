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
        private readonly Action<string> log;

        // Null for nowhere, and then so is the other.
        private Journey first;
        private SeenScene watched;

        public NextJourney(IMaps maps, Action<string> log)
        {
            this.maps = maps;
            this.log = log;
        }

        /// <summary>Whether a journey is asked for that nobody has taken yet.</summary>
        public bool IsAsked => first != null;

        /// <param name="start">Null or empty for the usual one.</param>
        /// <returns>Whether there is such a map, also when another journey came first.</returns>
        public bool AskForMap(string mapName, string start, bool isBetweenScenes)
        {
            if (!maps.Names.Contains(mapName, StringComparer.OrdinalIgnoreCase))
            {
                log($"There is no map \"{mapName}\" to go to.");
                return false;
            }

            Ask(new Journey(mapName) { Start = NullIfEmpty(start), IsBetweenScenes = isBetweenScenes }, null);
            return true;
        }

        /// <param name="entry">Null or empty for none.</param>
        /// <param name="scene">The scene that is watched with it; null for none.</param>
        public void AskForSave(ISave save, string entry, SeenScene scene) =>
            Ask(new Journey(save) { Entry = NullIfEmpty(entry) }, scene);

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
