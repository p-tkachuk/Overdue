using System.IO;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Saves;

namespace Overdue.Play
{
    /// <summary>
    /// Makes the record of a level as it stands when somebody enters it, on another thread, and has the pictures and
    /// models read that it shows. The pictures on its models are asked for by whoever draws them.
    /// </summary>
    internal static class Entering
    {
        /// <exception cref="InvalidDataException">The map cannot be read.</exception>
        /// <exception cref="FileNotFoundException">There is no such map.</exception>
        public static Level Make(Parts parts, string mapName, Arrival arrival)
        {
            Level level = parts.Levels.Enter(MapOf(parts, mapName), arrival);
            AskAhead(parts, level);
            return level;
        }

        /// <summary>The level of a save, in which all goes on from where it stood.</summary>
        /// <exception cref="InvalidDataException">The map cannot be read, or the save was made in another.</exception>
        /// <exception cref="FileNotFoundException">There is no such map.</exception>
        public static Level Make(Parts parts, ISave save)
        {
            Level level = save.Level(MapOf(parts, save.MapName));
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
