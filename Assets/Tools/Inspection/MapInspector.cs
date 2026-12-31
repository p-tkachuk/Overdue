using Overdue.App;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Tools.Flying;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// Shows what is where in a level: Tab opens a panel that shows, hides and highlights groups of things, pointing at
    /// a thing tells what it is and what it is linked to, and a click on an exit goes to its map. It is in a scene of
    /// its own, beside the flight through maps, which chooses the map and moves the eye. It runs after the flight and
    /// before the program, and draws over the picture when the program is done with the frame.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class MapInspector : MonoBehaviour
    {
        private const Key PANEL_KEY = Key.Tab;
        private static readonly Vector2 NOWHERE = new Vector2(-1f, -1f);

        [SerializeField] private Program program;
        [SerializeField] private MapFlight flight;
        [SerializeField] private Camera levelCamera;
        [SerializeField] private Shader fillShader;
        [SerializeField] private Shader lineShader;

        private readonly InspectionSettings settings = new InspectionSettings();
        private readonly HoverTracker tracker = new HoverTracker();
        private InspectionOverlays overlays;

        // Null while there is no level.
        private MapInspection inspection;
        private int shownRound;
        private bool isStale;

        private void Awake()
        {
            settings.Changed += () => isStale = true;
            flight.IsForInspection = true;
        }

        private void Start()
        {
            if (program.Folder.Data == null)
            {
                Debug.LogWarning("There is no copy of the game. The scene Main asks for its folder.");
                return;
            }

            program.Open();
            flight.Open();
        }

        private void Update()
        {
            // A click on the panel or on an exit is not for the game.
            if (IsPointing() && (overlays.IsOverPanel(Pointer()) || TooltipContent.LeadsToMap(inspection.Hovered)))
            {
                program.Game.Holds.Take(Holder.Tool, Things.Pointer);
            }
        }

        // The game has moved everybody, and the camera is where it stays in this frame.
        private void LateUpdate()
        {
            Follow(program.Game?.Level);
            if (!IsPointing())
            {
                if (overlays != null)
                {
                    overlays.IsShown = false;
                }

                return;
            }

            overlays.IsShown = true;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard[PANEL_KEY].wasPressedThisFrame)
            {
                overlays.SwitchPanel();
            }

            inspection.Follow(program.Game.Clock.Share);
            if (isStale || shownRound != inspection.Round)
            {
                isStale = false;
                shownRound = inspection.Round;
                overlays.Refresh(inspection.Level.Map.Name, inspection.Items);
            }

            overlays.Project(levelCamera, inspection.MiddleOf);
            Vector2 pointer = Pointer();
            SceneItem exit = tracker.Update(inspection, ReadPointer(pointer));
            overlays.Draw(levelCamera, inspection.Hovered, pointer);
            if (exit != null)
            {
                flight.GoTo(exit.ExitMap, exit.ExitStart);
            }
        }

        // Also before Unity takes in changed scripts, which leaves the drawing in the scene and forgets whose it is.
        private void OnDisable()
        {
            inspection?.End();
            inspection = null;
        }

        private void Follow(Level level)
        {
            if (inspection?.Level == level)
            {
                return;
            }

            inspection?.End();
            inspection = null;
            if (level != null)
            {
                overlays ??= new InspectionOverlays(transform, settings);
                inspection = new MapInspection(level, program.Parts, settings, fillShader, lineShader);
                isStale = true;
            }
        }

        // Not while the list of the maps lies over the level.
        private bool IsPointing() => inspection != null && inspection.Level == program.Game?.Level && !flight.IsListOpen;

        private PointerFrame ReadPointer(Vector2 pointer)
        {
            // While the mouse turns the view there is no pointer.
            if (Cursor.lockState == CursorLockMode.Locked || !levelCamera.pixelRect.Contains(pointer)
                || overlays.IsOverPanel(pointer))
            {
                return default;
            }

            return new PointerFrame(
                levelCamera.ScreenPointToRay(pointer), Mouse.current.leftButton.wasPressedThisFrame,
                overlays.MarkedUnder(pointer));
        }

        private static Vector2 Pointer() => Mouse.current?.position.ReadValue() ?? NOWHERE;
    }
}
