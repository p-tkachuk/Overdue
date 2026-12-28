using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// The solids of the world that stop somebody and show nothing: fences, and solids of which no side is drawn.
    /// </summary>
    internal static class UnseenWalls
    {
        /// <param name="isInvisible">Whether nothing is seen of a picture, by its name.</param>
        public static IEnumerable<SceneItem> Of(IMap map, Func<string, bool> isInvisible)
        {
            if (map.Bodies.Count == 0)
            {
                yield break;
            }

            var unseen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            bool IsUnseen(string picture)
            {
                if (picture == null)
                {
                    return true;
                }

                if (!unseen.TryGetValue(picture, out bool isUnseen))
                {
                    unseen.Add(picture, isUnseen = isInvisible(picture));
                }

                return isUnseen;
            }

            foreach (Solid solid in map.Bodies[0].Solids)
            {
                SceneItem wall = Describe(solid, IsUnseen);
                if (wall != null)
                {
                    yield return wall;
                }
            }
        }

        // Null when it is seen, stops nobody, or closes no solid.
        private static SceneItem Describe(Solid solid, Func<string, bool> isUnseen)
        {
            bool stopsPlayer = (solid.Matter & Matter.PlayerFence) != 0;
            bool stopsCharacters = (solid.Matter & Matter.CharacterFence) != 0;
            bool isFence = stopsPlayer || stopsCharacters;
            if (!isFence
                && ((solid.Matter & (Matter.Solid | Matter.Window)) == 0
                    || !solid.Sides.All(side => isUnseen(side.Picture))))
            {
                return null;
            }

            IReadOnlyList<Vector3[]> faces = SolidFaces.Of(solid);
            if (faces.Count == 0)
            {
                return null;
            }

            string title = !isFence ? "Unseen solid" : stopsPlayer ? "Fence" : "Fence for characters";
            string[] lines =
            {
                isFence ? "A fence of the world: nothing of it is drawn"
                    : "A solid of the world of which no side is drawn",
                !isFence ? "Stops: everybody"
                    : stopsPlayer && stopsCharacters ? "Stops: the player and characters"
                    : stopsPlayer ? "Stops: the player" : "Stops: characters only",
                $"Made of: {MatterOf(solid)}",
            };
            return new SceneItem(SceneCategory.InvisibleWall, ItemForm.Volume, title, () => lines) { Faces = faces };
        }

        // Only what has a name: a map can say more of a solid.
        private static string MatterOf(Solid solid) => string.Join(", ", Enum.GetValues(typeof(Matter)).Cast<Matter>()
            .Where(matter => matter != Matter.None && (solid.Matter & matter) == matter));
    }
}
