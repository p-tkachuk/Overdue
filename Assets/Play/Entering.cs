using System.IO;
using Overdue.Levels;
using Overdue.Maps;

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
            IMap map = parts.Maps.Read(mapName) ?? throw new FileNotFoundException($"There is no map \"{mapName}\".");
            Level level = parts.Levels.Enter(map, arrival);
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
