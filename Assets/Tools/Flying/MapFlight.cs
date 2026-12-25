using Overdue.App;
using Overdue.Holding;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Overdue.Tools.Flying
{
    /// <summary>
    /// Lets the player choose any map from a list and fly through it. The mouse turns the view, W, A, S and D move, E and
    /// Q go up and down, Shift goes faster, the wheel changes the speed, and Escape shows the list again. It is in the
    /// scene Main, and runs before the program, which shows in the same frame what this has chosen.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class MapFlight : MonoBehaviour
    {
        private const string HINT =
            "Choose a map. The mouse turns the view; W A S D move, E and Q go up and down, Shift goes faster, " +
            "the wheel changes the speed; Escape comes back to this list.";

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

        private MapMenuView list;
        private string chosen;
        private Flight flight;
        private float speed = FIRST_SPEED;
        private GameViewFocus focus;
        private float watchedUntil;

        /// <summary>Shows the list of the maps of the copy that the program has opened.</summary>
        public void Open()
        {
            list?.Discard();
            flight = null;
            list = MapMenuView.Create(transform, program.Parts.Maps.Names, Choose);
            list.SetStatus(HINT);
            ShowList(true);
        }

        private void Choose(string mapName)
        {
            chosen = mapName;
            flight = null;
            focus = new GameViewFocus();
            list.SetStatus($"{mapName} is being read...");
            program.Game.EnterMap(mapName);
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

            if (Time.realtimeSinceStartup < watchedUntil)
            {
                focus.Hold();
            }

            Keyboard keyboard = Keyboard.current;
            if (flight == null || keyboard == null)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                ShowList(!list.IsOpen);
            }

            if (!list.IsOpen)
            {
                // Without the focus nothing answers the keys and the mouse. A pointer shows that, and a click ends it.
                ShowPointer(!Application.isFocused);
                Fly(keyboard, Mouse.current);
            }

            program.Game.Shown.Eye = flight.ToEye(FIELD_OF_VIEW);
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
            flight = FlightStart.Of(program.Game.Level.Map);
            program.Game.Shown.Eye = flight.ToEye(FIELD_OF_VIEW);
            program.Game.Holds.Take(Holder.Tool, Things.Keys | Things.Pointer | Things.Leader | Things.View);
            list.SetStatus(HINT);
            ShowList(false);
        }

        private void Fly(Keyboard keyboard, Mouse mouse)
        {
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
            ShowPointer(isShown);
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
