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
    /// speed. F10 changes between both, Escape shows the list again, and F9 the music and the scenes of the map. It is in
    /// the scene Main, where new games and saves are in the list too, and in that of the map inspector, which only looks
    /// at maps. It runs before the program, which shows in the same frame what this has chosen.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class MapFlight : MonoBehaviour
    {
        private const string HINT =
            "Begin a new game, or choose a map or one of your saves behind them. You walk with the game's own keys. F10 flies instead, and walks again from where you are: " +
            "then W A S D move, E and Q go up and down, Shift goes faster, the wheel changes the speed. " +
            "F9 lists the music and the scenes of the map. Escape comes back to this list.";

        private const string INSPECTORS_HINT =
            "Choose a map. You fly through it: W A S D move, E and Q go up and down, Shift goes faster. " +
            "The mouse turns the view while one of these keys or the right button is held, and the wheel then changes " +
            "the speed. F10 walks from where you are, with the game's own keys, and flies again. " +
            "F9 lists the music and the scenes of the map. Escape comes back to this list.";

        // The first of the list. In the game its own menu has it.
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
        private LevelListsView extras;
        private string chosen;

        // Null while the player walks, and before a map is there.
        private Flight flight;
        private float speed = FIRST_SPEED;

        // Whether the map on its way is flown through as well.
        private bool fliesOn;
        private GameViewFocus focus;
        private float watchedUntil;

        // The last level that the party was kept out of.
        private Level lookedAt;

        /// <summary>
        /// Whether maps are only looked at, and things in them pointed at. The list then has the maps alone, nobody of
        /// the party is seen in them, and one flies at first. The pointer is free, and the mouse turns the view only
        /// while a key of the flight or the right button is held. To be set before <see cref="Open"/>.
        /// </summary>
        internal bool IsForInspection { get; set; }

        /// <summary>Whether a list lies over the level, or a scene is seen that was chosen from one.</summary>
        internal bool IsListOpen => list != null && HasPanel;

        private bool HasPanel => list.IsOpen || extras.IsOpen;

        private string Hint => IsForInspection ? INSPECTORS_HINT : HINT;

        /// <summary>
        /// Shows the list of the maps of the copy that the program has opened, and but for the inspector of its saves.
        /// </summary>
        public void Open()
        {
            list?.Discard();
            extras?.Discard();
            extras = new LevelListsView(
                transform, program.Parts.Files, program.Parts.DialogCommands, program.Game.Holds);
            flight = null;
            IEnumerable<string> names = program.Parts.Maps.Names;
            if (!IsForInspection)
            {
                FindSaves();
                names = names.Prepend(NEW_GAME).Concat(saves.Keys);
            }

            list = MapMenuView.Create(transform, names.ToList(), Choose);
            list.SetStatus(Hint);
            ShowList(true);
        }

        /// <summary>Goes to a map as through an exit. Who flies, flies on from where the leader comes in.</summary>
        /// <param name="start">The name of the start there; null for the map's usual one.</param>
        internal void GoTo(string map, string start)
        {
            fliesOn = flight != null;
            ReadAhead(map);
            ShowList(true);
            program.Game.EnterMap(map, LEADER, start);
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
            // The inspector begins in flight, and then goes on as it was.
            fliesOn = IsForInspection && (flight != null || program.Game.Level == null);
            ReadAhead(name);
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

        private void ReadAhead(string name)
        {
            chosen = name;
            flight = null;
            focus = new GameViewFocus();
            list.SetStatus($"{name} is being read...");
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

            // It may be one that was walked to through an exit.
            KeepPartyOut();

            // Another tool has the keys: this one never stops the time.
            if (program.Game.Holds.Of(Things.Time) == Holder.Tool)
            {
                return;
            }

            // A scene that was asked for is seen, and skipped, as in the game.
            program.Game.Holds.LetGo(Holder.Tool, IN_FLIGHT);
            if (extras.IsWatching() && !extras.IsOpen && !keyboard.f9Key.wasPressedThisFrame)
            {
                return;
            }

            // What this has is let go of a frame after it ends, so that the game is not told of the key that ended it,
            // and its view begins where the leader has been put.
            Things kept = Needed();
            Switch(keyboard);
            program.Game.Holds.Take(Holder.Tool, kept | Needed());
            if (extras.IsOpen)
            {
                extras.Refresh(program.Game.Level);
            }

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
                if (extras.IsOpen)
                {
                    ShowExtras(false);
                }
                else
                {
                    ShowList(!list.IsOpen);
                }
            }
            else if (keyboard.f9Key.wasPressedThisFrame && !list.IsOpen)
            {
                ShowExtras(!extras.IsOpen);
            }
            else if (keyboard.f10Key.wasPressedThisFrame && !HasPanel)
            {
                Level level = program.Game.Level;
                if (flight == null)
                {
                    flight = new Flight(program.Game.Shown.Eye);
                    if (IsForInspection)
                    {
                        UnseenWalker.Enter(level, isWalking: false);
                    }
                }
                else if (Land(level))
                {
                    flight = null;
                }
            }
        }

        private bool Land(Level level) => IsForInspection
            ? UnseenWalker.Land(level, program.Parts.Levels, LEADER, flight) : Landing.Land(level, flight);

        // Only as a level comes in: later there is nobody but who was let in to walk.
        private void KeepPartyOut()
        {
            if (IsForInspection && lookedAt != program.Game.Level)
            {
                lookedAt = program.Game.Level;
                UnseenWalker.Enter(lookedAt, isWalking: flight == null);
            }
        }

        private Things Needed() =>
            flight != null ? IN_FLIGHT : HasPanel ? WHILE_THE_LIST_IS_OPEN : Things.None;

        private void Arrive()
        {
            if (program.Game.IsLoading)
            {
                return;
            }

            if (program.Game.Level == null)
            {
                list.SetStatus($"{chosen} could not be read; the log says why. {Hint}");
                chosen = null;
                return;
            }

            chosen = null;
            watchedUntil = Time.realtimeSinceStartup + WATCHED_SECONDS;
            Level level = program.Game.Level;

            // Some maps are only for scenes, and nobody can stand where one would begin.
            if (fliesOn || !Landing.HasRoom(level, level.Leader?.Place ?? default))
            {
                flight = fliesOn ? FlightStart.Of(level) : FlightStart.Of(level.Map);
                program.Game.Views[Holder.Tool] = flight.ToEye(FIELD_OF_VIEW);
            }

            KeepPartyOut();
            list.SetStatus(Hint);
            ShowList(false);
            program.Game.Holds.LetGo(Holder.Tool, IN_FLIGHT);
            program.Game.Holds.Take(Holder.Tool, Needed());
        }

        private void Fly(Keyboard keyboard, Mouse mouse)
        {
            if (HasPanel)
            {
                return;
            }

            float ahead = Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed);
            float aside = Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed);
            float up = Axis(keyboard.eKey.isPressed, keyboard.qKey.isPressed);
            bool isTurning = !IsForInspection || ahead != 0f || aside != 0f || up != 0f
                || (mouse != null && mouse.rightButton.isPressed);

            // Without the focus nothing answers the keys and the mouse. A pointer shows that, and a click ends it.
            ShowPointer(!Application.isFocused || !isTurning);
            if (mouse != null && isTurning)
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
            flight.Move(ahead, aside, up, pace * Time.unscaledDeltaTime);
        }

        private void ShowList(bool isShown)
        {
            list.IsOpen = isShown;
            extras.IsOpen &= !isShown;
            ShowPointer(isShown || flight == null);
        }

        private void ShowExtras(bool isShown)
        {
            extras.IsOpen = isShown;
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
