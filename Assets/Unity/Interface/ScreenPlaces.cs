using UnityEngine;
using GamePlace = System.Numerics.Vector2;

namespace Overdue.Unity.Interface
{
    /// <summary>Turns places of the window into those of the game's screen and back.</summary>
    public static class ScreenPlaces
    {
        /// <param name="place">As Unity gives the mouse's: in pixels, from the window's lower left up.</param>
        /// <param name="width">That of the window, in pixels.</param>
        /// <param name="height">That of the window, in pixels.</param>
        public static GamePlace ToGame(Vector2 place, float width, float height)
        {
            var screen = new GameScreen(width, height);
            return new GamePlace(
                (place.x - screen.Left) / screen.Scale, (height - place.y - screen.Top) / screen.Scale);
        }

        /// <param name="place">On the game's screen, from its upper left to the right and down.</param>
        /// <param name="width">That of the window, in pixels.</param>
        /// <param name="height">That of the window, in pixels.</param>
        /// <returns>In pixels, from the window's lower left up.</returns>
        public static Vector2 FromGame(GamePlace place, float width, float height)
        {
            var screen = new GameScreen(width, height);
            return new Vector2(
                screen.Left + place.X * screen.Scale, height - (screen.Top + place.Y * screen.Scale));
        }
    }
}
