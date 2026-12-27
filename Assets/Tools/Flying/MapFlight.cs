using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.App;
using Overdue.Flow;
using Overdue.Holding;
using Overdue.Levels;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Overdue.Tools.Flying
{
    /// <summary>
    /// Lets the player choose any map from a list, and walk there with the game's own keys or fly through it. In flight
    /// the mouse turns the view, W, A, S and D move, E and Q go up and down, Shift goes faster, and the wheel changes the
    /// speed. F10 changes between both, and Escape shows the list again. It is in the scene Main, and runs before the
    /// program, which shows in the same frame what this has chosen.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class MapFlight : MonoBehaviour
    {
        private const string HINT =
            "Begin a new game, or choose a map or one of your saves behind them. You walk with the game's own keys. F10 flies instead, and walks again from where you are: " +
            "then W A S D move, E and Q go up and down, Shift goes faster, the wheel changes the speed. " +
            "Escape comes back to this list.";

        // The first of the list. The game has a menu of its own for it, which is still to come.
        private const string NEW_GAME = "New game";

        // Who leads through a map that is entered from the list.
        private const string LEADER = "character_boots";

        private const Things WHILE_THE_LIST_IS_OPEN = Things.Keys | Things.Pointer | Things.Leader;
        private const Things IN_FLIGHT = WHILE_THE_LIST_IS_OPEN | Things.View;

        private const float FIELD_OF_VIEW = 90f;
        private const float DEGREES_PER_PIXEL = 0.1f;

        // In units of the map, which are inches, for each second.
        private const float FIRST_SPEED = 160f;
        private const float LOWEST_SPEED = 20f;
        private const float HIGHEST_SPEED = 4000f;
        private const float SPEED_STEP = 1.25f;
        private const float FASTER = 4f;

        // How long after a map is there the view's focus is still watched: its first pictures take long too.
        private const float WATCHED_SECONDS = 2f;

        [SerializeField] private Program program;

        // By the names that the list shows.
        private readonly Dictionary<string, string> saves = new Dictionary<string, string>();

        private MapMenuView list;
        private string chosen;

        // Null while the player walks, and before a map is there.
        private Flight flight;
        private float speed = FIRST_SPEED;
        private GameViewFocus focus;
        private float watchedUntil;

        /// <summary>Shows the list of the maps and saves of the copy that the program has opened.</summary>
        public void Open()
        {
            list?.Discard();
            flight = null;
            FindSaves();
            IEnumerable<string> names = program.Parts.Maps.Names.Prepend(NEW_GAME).Concat(saves.Keys);
            list = MapMenuView.Create(transform, names.ToList(), Choose);
            list.SetStatus(HINT);
            ShowList(true);
        }

        private void FindSaves()
        {
            saves.Clear();
            var folder = new DirectoryInfo(Path.Combine(program.Folder.Data, "SAVE"));
            if (folder.Exists)
            {
                foreach (FileInfo file in folder.GetFiles("anoxsave*.sav", SearchOption.AllDirectories))
                {
                    saves[$"{file.Directory.Name} {Path.GetFileNameWithoutExtension(file.Name)}"] = file.FullName;
                }
            }
        }

        private void Choose(string name)
        {
            chosen = name;
            flight = null;
            focus = new GameViewFocus();
            list.SetStatus($"{name} is being read...");
            if (name == NEW_GAME)
            {
                BeginNewGame();
                return;
            }

            if (!saves.TryGetValue(name, out string file))
            {
                program.Game.EnterMap(name, LEADER);
                return;
            }

            try
            {
                program.Game.Continue(program.Game.Saves.Read(File.ReadAllBytes(file)));
            }
            catch (IOException error)
            {
                chosen = null;
                list.SetStatus($"{name} could not be read: {error.Message} {HINT}");
            }
            catch (InvalidDataException error)
            {
                chosen = null;
                list.SetStatus($"{name} is no save that can be read: {error.Message} {HINT}");
            }
        }

        // Its level is on its way at once, as with all that is chosen here, and not only after the next frame.
        private void BeginNewGame()
        {
            IFlow flow = program.Game.Flow;
            if (flow.BeginNewGame(Difficulty.Normal) && flow.Take() is Journey journey)
            {
                program.Game.Continue(journey.Save, journey.Entry);
            }
        }

        private void Update()
        {
            if (list == null || program.Game == null)
            {
                return;
            }

            if (chosen != null)
            {
                focus.Hold();
                Arrive();
                return;
            }

            // On the way to a map that the leader has walked to.
            if (program.Game.IsLoading)
            {
                watchedUntil = Time.realtimeSinceStartup + WATCHED_SECONDS;
            }

            if (Time.realtimeSinceStartup < watchedUntil)
            {
                focus.Hold();
            }

            Keyboard keyboard = Keyboard.current;
            if (program.Game.Level == null || keyboard == null)
            {
                return;
            }

            // What this has is let go of a frame after it ends, so that the game is not told of the key that ended it,
            // and its view begins where the leader has been put.
            Things kept = Needed();
            Switch(keyboard);
            Hold(kept | Needed());
            if (flight != null)
            {
                Fly(keyboard, Mouse.current);
                program.Game.Views[Holder.Tool] = flight.ToEye(FIELD_OF_VIEW);
            }
        }

        private void Switch(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                ShowList(!list.IsOpen);
            }
            else if (keyboard.f10Key.wasPressedThisFrame && !list.IsOpen)
            {
                Level level = program.Game.Level;
                if (flight == null)
                {
                    flight = new Flight(program.Game.Shown.Eye);
                }
                else if (Landing.Land(level, flight))
                {
                    flight = null;
                }
            }
        }

        private Things Needed() =>
            flight != null ? IN_FLIGHT : list.IsOpen ? WHILE_THE_LIST_IS_OPEN : Things.None;

        private void Hold(Things things)
        {
            program.Game.Holds.LetGo(Holder.Tool, IN_FLIGHT);
            program.Game.Holds.Take(Holder.Tool, things);
        }

        private void Arrive()
        {
            if (program.Game.IsLoading)
            {
                return;
            }

            if (program.Game.Level == null)
            {
                list.SetStatus($"{chosen} could not be read; the log says why. {HINT}");
                chosen = null;
                return;
            }

            chosen = null;
            watchedUntil = Time.realtimeSinceStartup + WATCHED_SECONDS;
            Level level = program.Game.Level;

            // Some maps are only for scenes, and nobody can stand where one would begin.
            if (!Landing.HasRoom(level, level.Leader?.Place ?? default))
            {
                flight = FlightStart.Of(level.Map);
                program.Game.Views[Holder.Tool] = flight.ToEye(FIELD_OF_VIEW);
            }

            list.SetStatus(HINT);
            ShowList(false);
            Hold(Needed());
        }

        private void Fly(Keyboard keyboard, Mouse mouse)
        {
            if (list.IsOpen)
            {
                return;
            }

            // Without the focus nothing answers the keys and the mouse. A pointer shows that, and a click ends it.
            ShowPointer(!Application.isFocused);
            if (mouse != null)
            {
                Vector2 moved = mouse.delta.ReadValue() * DEGREES_PER_PIXEL;
                flight.Turn(moved.x, moved.y);
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0f)
                {
                    speed = Mathf.Clamp(speed * Mathf.Pow(SPEED_STEP, Mathf.Sign(wheel)), LOWEST_SPEED, HIGHEST_SPEED);
                }
            }

            float pace = speed * (keyboard.shiftKey.isPressed ? FASTER : 1f);
            flight.Move(
                Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed),
                Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed),
                Axis(keyboard.eKey.isPressed, keyboard.qKey.isPressed),
                pace * Time.unscaledDeltaTime);
        }

        private void ShowList(bool isShown)
        {
            list.IsOpen = isShown;
            ShowPointer(isShown || flight == null);
        }

        private static void ShowPointer(bool isShown)
        {
            CursorLockMode wanted = isShown ? CursorLockMode.None : CursorLockMode.Locked;
            if (Cursor.lockState != wanted || Cursor.visible != isShown)
            {
                Cursor.visible = isShown;
                Cursor.lockState = wanted;
            }
        }

        private static float Axis(bool isMore, bool isLess) => (isMore ? 1f : 0f) - (isLess ? 1f : 0f);
    }
}
