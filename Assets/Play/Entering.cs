using System.IO;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Play
{
    /// <summary>
    /// Makes the record of a level as it stands when somebody enters it, on another thread, and has the pictures and
    /// models read that it shows. The pictures on its models are asked for by whoever draws them.
    /// </summary>
    internal static class Entering
    {
        /// <summary>
        /// The name under which a map is entered: that by which it was asked for, or for the player who has quests
        /// mended the same in small letters, by whatever way one comes in. What is gone from the map goes along.
        /// </summary>
        /// <param name="story">Null for none.</param>
        public static string NameOf(Parts parts, string mapName, Story story)
        {
            if (!parts.Choices.MendsQuests)
            {
                return mapName;
            }

            string name = mapName.ToLowerInvariant();
            story?.Gone.Respell(mapName, name);
            return name;
        }

        /// <exception cref="InvalidDataException">The map cannot be read.</exception>
        /// <exception cref="FileNotFoundException">There is no such map.</exception>
        public static Level Make(Parts parts, string mapName, Arrival arrival)
        {
            Level level = parts.Levels.Enter(MapOf(parts, mapName), arrival);
            AskAhead(parts, level);
            return level;
        }

        /// <summary>The level of a save, in which all goes on from where it stood.</summary>
        /// <param name="mapName">That of the save, as <see cref="NameOf"/> gives it.</param>
        /// <exception cref="InvalidDataException">The map cannot be read, or the save was made in another.</exception>
        /// <exception cref="FileNotFoundException">There is no such map.</exception>
        public static Level Make(Parts parts, ISave save, string mapName)
        {
            Level level = save.Level(MapOf(parts, mapName));
            AskAhead(parts, level);
            return level;
        }

        private static IMap MapOf(Parts parts, string name) =>
            parts.Maps.Read(name) ?? throw new FileNotFoundException($"There is no map \"{name}\".");

        private static void AskAhead(Parts parts, Level level)
        {
            foreach (Face face in level.Map.Faces)
            {
                foreach (string picture in face.Surface.Pictures)
                {
                    parts.Pictures.Ahead(picture);
                }
            }

            foreach (Entity entity in level.Entities)
            {
                if (!string.IsNullOrEmpty(entity.Look.Model))
                {
                    parts.Models.Ahead(parts.ModelFiles.Name(entity.Look.Model).Path);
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
