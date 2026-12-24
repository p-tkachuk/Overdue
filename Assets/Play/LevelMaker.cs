using System.IO;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Play
{
    /// <summary>
    /// Makes the record of a level that nobody has been in, on another thread. So far it holds the map and its weather
    /// and none of the things in it: those come with the part Levels.
    /// </summary>
    internal static class LevelMaker
    {
        /// <exception cref="InvalidDataException">The map cannot be read.</exception>
        /// <exception cref="FileNotFoundException">There is no such map.</exception>
        public static Level Make(Parts parts, string mapName)
        {
            IMap map = parts.Maps.Read(mapName) ?? throw new FileNotFoundException($"There is no map \"{mapName}\".");
            var level = new Level(map) { Weather = parts.Weathers.Of(map) };
            AskAhead(parts, level);
            return level;
        }

        private static void AskAhead(Parts parts, Level level)
        {
            foreach (Face face in level.Map.Faces)
            {
                foreach (string picture in face.Surface.Pictures)
                {
                    parts.Pictures.Ahead(picture);
                }
            }

            if (level.Weather.Sky != null)
            {
                foreach (string picture in level.Weather.Sky.Pictures)
                {
                    parts.Pictures.Ahead(picture);
                }
            }
        }
    }
}
