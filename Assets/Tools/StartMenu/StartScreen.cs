using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.App;
using Overdue.Settings;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.StartMenu
{
    /// <summary>
    /// The first screen of the program: where the game is read from, a box to choose another folder, what the player
    /// can choose, and Start and Quit. It must show before any game is found, so it is made of Unity's own pieces and
    /// font, and of shapes drawn here, with none of the game's files. A card of dark layered surfaces with thin
    /// borders; the accent marks only the main action, the choice and what is on.
    /// </summary>
    internal sealed class StartScreen : MonoBehaviour
    {
        // Above everything else.
        private const int SORTING_ORDER = 1100;

        // The card, in the canvas's units: at least 1920 by 1080 of them, whatever the window's shape.
        private const float CARD_WIDTH = 1560f;
        private const float CARD_HEIGHT = FOOTER_TOP + 136f;
        private const float PAD = 44f;
        private const float WIDTH = CARD_WIDTH - 2f * PAD;
        private const float FOLDER_TOP = 172f;

        // Two columns of switches: what we add over what is about the display at the left, and what we mend at the right.
        private const float COLUMN_GAP = 28f;
        private const float COLUMN_WIDTH = (WIDTH - COLUMN_GAP) / 2f;
        private const float RIGHT = PAD + COLUMN_WIDTH + COLUMN_GAP;
        private const float COLUMNS_TOP = 330f;

        // From a heading to the first switch below it: with a line about the switches between them, and without.
        private const float BELOW_NOTE = 58f;
        private const float BELOW_HEADING = 28f;
        private const float FIRST_ROW_TOP = COLUMNS_TOP + BELOW_NOTE;
        private const float ROW_STEP = SwitchRow.HEIGHT + 8f;
        private const float DISPLAY_TOP = FIRST_ROW_TOP + 2f * ROW_STEP + 14f;

        // Below the longer column.
        private const int MOST_ROWS = 4;
        private const float FOOTER_TOP = FIRST_ROW_TOP + MOST_ROWS * ROW_STEP + 18f;

        private static readonly Color BACK_TOP = new Color32(12, 20, 24, 255);
        private static readonly Color BACK_BOTTOM = new Color32(4, 5, 6, 255);

        private readonly List<Selectable> order = new List<Selectable>();
        private readonly List<SwitchRow> switches = new List<SwitchRow>();

        // The same by column, from the top.
        private readonly List<Selectable> leftSwitches = new List<Selectable>();
        private readonly List<Selectable> rightSwitches = new List<Selectable>();

        private GameFolder gameFolder;
        private Choices choices;
        private Action keepChoices;
        private Action start;
        private StartControls controls;
        private FolderBox folder;
        private Button startButton;
        private Text startLabel;

        /// <param name="keepChoices">Carries out and keeps the choices, asked after each change.</param>
        /// <param name="start">
        /// Starts the game, once the screen has gone; null when there is nothing to start.
        /// </param>
        public static StartScreen Create(
            Transform parent, GameFolder gameFolder, Choices choices, Action keepChoices, Action start)
        {
            var screenObject = new GameObject("Start Screen");
            screenObject.transform.SetParent(parent, false);
            var screen = screenObject.AddComponent<StartScreen>();
            screen.gameFolder = gameFolder;
            screen.choices = choices;
            screen.keepChoices = keepChoices;
            screen.start = start;
            screen.Build();
            return screen;
        }

        private void Build()
        {
            controls = new StartControls();
            Cursor.visible = true;
            BuildCard();
            BuildHeader();
            controls.Heading("GAME FOLDER", PAD, FOLDER_TOP);
            folder = new FolderBox(controls, PAD, FOLDER_TOP + 30f, WIDTH, gameFolder, ShowStart);
            BuildSwitches();
            Button quit = BuildFooter();

            order.AddRange(folder.Controls);
            order.AddRange(switches.Select(row => row.Toggle));
            order.Add(quit);
            order.Add(startButton);
            LinkControls();
            LinkColumns(leftSwitches, rightSwitches);
            ShowStart();
            Selectable first = switches[0].Toggle;
            if (!folder.IsReady)
            {
                first = folder.Controls[0];
            }
            else if (startButton.interactable)
            {
                first = startButton;
            }

            Select(first);
        }

        private void BuildCard()
        {
            Canvas canvas = UiKit.CreateCanvas("StartScreenCanvas", transform, SORTING_ORDER, true);
            // The card fits a window of any shape: the canvas is never smaller than its 1920 by 1080 either way.
            canvas.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var back = UiKit.CreateRect("Background", canvas.transform).gameObject.AddComponent<RawImage>();
            back.texture = controls.Gradient(BACK_TOP, BACK_BOTTOM);
            UiKit.Stretch(back.rectTransform);

            // A darker edge round the card, then its surface.
            Image edge = Shape("Card", canvas.transform, Color.black, controls.Rounded);
            edge.rectTransform.anchorMin = edge.rectTransform.anchorMax = edge.rectTransform.pivot =
                new Vector2(0.5f, 0.5f);
            edge.rectTransform.sizeDelta = new Vector2(CARD_WIDTH + 2f, CARD_HEIGHT + 2f);
            Image surface = Shape("Surface", edge.transform, PANEL, controls.Rounded);
            Inset(surface.rectTransform, 1f);
            Image rim = Shape("Rim", surface.transform, LINE, controls.Rounded);
            Inset(rim.rectTransform, 0f);
            Image inside = Shape("Inside", rim.transform, PANEL, controls.Rounded);
            Inset(inside.rectTransform, 1f);
            Brackets(edge.rectTransform);
            controls.Card = surface.transform;
        }

        private void BuildHeader()
        {
            Text title = controls.Label(controls.Card, "OVERDUE", 46, TEXT, FontStyle.Bold);
            Place(title.rectTransform, PAD, 34f, 400f, 56f);
            Text subtitle =
                controls.Label(controls.Card, "Anachronox, played from your own copy of the game", 19, TEXT_MUTED);
            Place(subtitle.rectTransform, PAD, 92f, 800f, 26f);
            // The accent under the title, short; then the divider across.
            Place(Shape("Accent", controls.Card, CYAN, null).rectTransform, PAD, 130f, 56f, 3f);
            Place(Shape("Divider", controls.Card, LINE, null).rectTransform, PAD, 145f, WIDTH, 1f);
        }

        private void BuildSwitches()
        {
            controls.Heading("IMPROVEMENTS", PAD, COLUMNS_TOP);
            Note("Our additions to the game. Leave them off to play it as it was.", PAD);
            AddSwitch(leftSwitches, FIRST_ROW_TOP, "Skippable cinematics",
                "Hold Escape over a cinematic to skip it; the game has no way to skip one. Off, every cinematic plays to " +
                "its end.",
                choices.CanSkipScenes, isOn => choices.CanSkipScenes = isOn);
            AddSwitch(leftSwitches, FIRST_ROW_TOP + ROW_STEP, "Enhanced graphics",
                "Draws the picture finer: smooth letters and pictures at any size, smooth edges (4x multisampling), " +
                "sharp textures seen at a slant, and the 3D world drawn at twice the screen's size. This is slower.",
                choices.HasSmoothPictures, isOn => choices.HasSmoothPictures = isOn);

            controls.Heading("DISPLAY", PAD, DISPLAY_TOP);
            AddSwitch(leftSwitches, DISPLAY_TOP + BELOW_HEADING, "V-sync",
                "Each frame waits for the display's refresh, so the picture does not tear. Off, more frames are drawn " +
                "than the display shows, which can tear the picture.",
                choices.WaitsForScreen, isOn => choices.WaitsForScreen = isOn);

            controls.Heading("FIXES", RIGHT, COLUMNS_TOP);
            Note("Repairs of the game's own faults. Leave them off to keep it as it was.", RIGHT);
            AddSwitch(rightSwitches, FIRST_ROW_TOP, "Moving billboards",
                "The screens that show advertisements play the pictures that their models have. In the game each stands " +
                "still on one.",
                choices.HasMovingBillboards, isOn => choices.HasMovingBillboards = isOn);
            AddSwitch(rightSwitches, FIRST_ROW_TOP + ROW_STEP, "Lab building exit",
                "The last door before the lab building's exit to the Sunder strip goes up when it is used, where in the " +
                "game it never opens, and the strip's way back into the service tunnel ends by the lab.",
                choices.MendsStuckDoor, isOn => choices.MendsStuckDoor = isOn);
            AddSwitch(rightSwitches, FIRST_ROW_TOP + 2f * ROW_STEP, "Tower door",
                "The outer door of the tower on Hephaestus opens once the Abbot's two tasks are done. In the game it " +
                "stays shut until the party has left the planet for good.",
                choices.MendsTowerDoor, isOn => choices.MendsTowerDoor = isOn);
            AddSwitch(rightSwitches, FIRST_ROW_TOP + 3f * ROW_STEP, "Skill books",
                "The seller in the Mystech Museum no longer offers the book of Rho's skill to a party that has it or has " +
                "read it. In the game he does, and to learn it twice breaks the skills.",
                choices.MendsMisspeltAnswers, isOn => choices.MendsMisspeltAnswers = isOn);
        }

        private void Note(string about, float left)
        {
            Text note = controls.Label(controls.Card, about, 17, TEXT_FAINT);
            Place(note.rectTransform, left, COLUMNS_TOP + 24f, COLUMN_WIDTH, 24f);
        }

        private void AddSwitch(
            List<Selectable> column, float top, string title, string help, bool isOn, Action<bool> set)
        {
            var row = new SwitchRow(
                controls, column == leftSwitches ? PAD : RIGHT, top, COLUMN_WIDTH, title, help, isOn, value =>
                {
                    set(value);
                    keepChoices();
                });
            switches.Add(row);
            column.Add(row.Toggle);
        }

        private Button BuildFooter()
        {
            Place(Shape("Divider", controls.Card, LINE, null).rectTransform, PAD, FOOTER_TOP, WIDTH, 1f);
            Text help = controls.Label(controls.Card, string.Empty, 16, TEXT_FAINT);
            help.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(help.rectTransform, PAD, FOOTER_TOP + 30f, 980f, 60f);
            controls.HelpLine = help;

            const float START_WIDTH = 230f;
            const float QUIT_WIDTH = 150f;
            const float GAP = 14f;
            const float START_LEFT = CARD_WIDTH - PAD - START_WIDTH;
            (startButton, startLabel) = controls.Primary("Start Game", START_LEFT, FOOTER_TOP + 32f, START_WIDTH, 56f,
                start != null ? "Start Anachronox." : "There is nothing to start yet: the game is still being written.",
                Leave);
            return controls.Secondary("Quit", START_LEFT - GAP - QUIT_WIDTH, FOOTER_TOP + 32f, QUIT_WIDTH, 56f,
                "Leave without playing.", Quit);
        }

        // The arrows go round all controls, in their order from the top.
        private void LinkControls()
        {
            for (int index = 0; index < order.Count; index++)
            {
                Navigation navigation = order[index].navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnUp = navigation.selectOnLeft = order[(index + order.Count - 1) % order.Count];
                navigation.selectOnDown = navigation.selectOnRight = order[(index + 1) % order.Count];
                order[index].navigation = navigation;
            }
        }

        // From a switch, left and right go to the one beside it instead, or to the last where there is none.
        private static void LinkColumns(List<Selectable> left, List<Selectable> right)
        {
            for (int row = 0; row < left.Count; row++)
            {
                Navigation navigation = left[row].navigation;
                navigation.selectOnRight = right[Mathf.Min(row, right.Count - 1)];
                left[row].navigation = navigation;
            }

            for (int row = 0; row < right.Count; row++)
            {
                Navigation navigation = right[row].navigation;
                navigation.selectOnLeft = left[Mathf.Min(row, left.Count - 1)];
                right[row].navigation = navigation;
            }
        }

        private void Update()
        {
            folder.Light();
            switches.ForEach(row => row.Slide(Time.unscaledDeltaTime));

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.tabKey.wasPressedThisFrame)
            {
                return;
            }

            // Tab and Shift+Tab go round the controls, as the arrows do.
            GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            int at = Mathf.Max(0, order.FindIndex(control => control.gameObject == current));
            int step = keyboard.shiftKey.isPressed ? -1 : 1;
            for (int tried = 1; tried <= order.Count; tried++)
            {
                Selectable next = order[(at + step * tried + order.Count * 2) % order.Count];
                if (next.IsInteractable())
                {
                    Select(next);
                    return;
                }
            }
        }

        private void ShowStart()
        {
            startButton.interactable = folder.IsReady && start != null;
            startLabel.color = startButton.interactable ? PRIMARY_TEXT : TEXT_FAINT;
        }

        private void Leave()
        {
            Destroy(gameObject);
            start();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void Select(Selectable control)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(control.gameObject);
            }

            if (control is InputField input)
            {
                input.ActivateInputField();
            }
        }

        private void OnDestroy() => controls.Dispose();
    }
}
