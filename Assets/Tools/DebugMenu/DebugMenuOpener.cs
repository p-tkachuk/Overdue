using Overdue.App;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Play;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>
    /// Opens and closes the debug menu with the key left of 1, wherever a story is played, in a build too: also over a
    /// conversation, a scene, a battle and the photo camera, but not over the game's own menus. All stands still under
    /// it. It is in the scene Main, and runs behind the choice of a map and before the program.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class DebugMenuOpener : MonoBehaviour
    {
        private const Things HELD = Things.Keys | Things.Pointer | Things.Leader | Things.Time;

        [SerializeField] private Program program;

        private DebugMenuScreen screen;

        // What the menu was opened on. The game is null when nothing of it is held.
        private Game game;
        private Level level;
        private PlayedStory play;

        /// <summary>Whether the menu could open now.</summary>
        /// <param name="game">Null for none.</param>
        internal static bool CanOpen(Game game) =>
            game?.Story != null && game.Level != null && !game.IsLoading && !game.IsStill
            && game.Holds.Of(Things.Keys) < Holder.Menu;

        /// <summary>The story of a game as the menu changes it, by what goes on in the game now.</summary>
        internal static PlayedStory StoryOf(Game game, Parts parts)
        {
            // A battle has the keys as long as it runs, and whoever looks through the photo camera does not walk.
            Holder keys = game.Holds.Of(Things.Keys);
            bool isWalking = keys == Holder.Walking && game.Holds.Of(Things.Leader) == Holder.Walking
                && game.Holds.Of(Things.View) == Holder.Walking;
            return new PlayedStory(parts, game.Story, keys == Holder.Battle, isWalking);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            // With Shift the key is for the display of the frame rate.
            bool isAsked = keyboard != null && keyboard.backquoteKey.wasPressedThisFrame && !keyboard.shiftKey.isPressed;
            if (screen != null && screen.IsOpen)
            {
                if (!IsStillThere())
                {
                    screen.Close();
                    LetGo();
                }
                else if (isAsked)
                {
                    screen.Close();
                }
                else
                {
                    screen.Step(keyboard, Time.unscaledDeltaTime);
                }
            }
            else if (isAsked && game == null && CanOpen(program.Game))
            {
                Open();
            }

            // The key that has closed the menu is not one for the game, which gets the keys again once it is up.
            if (game != null && !screen.IsOpen
                && (keyboard == null || !keyboard.escapeKey.isPressed && !keyboard.backquoteKey.isPressed))
            {
                LetGo();
            }

            game?.Holds.Take(Holder.Tool, HELD);
        }

        // After the game has set the pointer for itself.
        private void LateUpdate()
        {
            CursorLockMode wanted = Controls.FreePointer;
            if (game != null && (!Cursor.visible || Cursor.lockState != wanted))
            {
                Cursor.lockState = wanted;
                Cursor.visible = true;
            }
        }

        private void Open()
        {
            game = program.Game;
            level = game.Level;
            play = StoryOf(game, program.Parts);
            if (screen == null)
            {
                screen = DebugMenuScreen.Create(transform);
            }

            screen.Open(play);
        }

        private bool IsStillThere() =>
            game == program.Game && game.Story == play.Story && game.Level == level && !game.IsLoading;

        private void LetGo()
        {
            game.Holds.LetGo(Holder.Tool, HELD);
            game = null;
        }
    }
}
