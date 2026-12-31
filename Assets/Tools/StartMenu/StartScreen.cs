using System;
using System.Linq;
using Overdue.App;
using Overdue.Settings;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.StartMenu
{
    /// <summary>
    /// The first screen of the program: where the game is read from, a box to choose another folder, what the player
    /// can choose, and Start and Quit. What we mend in the game has a page of its own. It must show before any game is
    /// found, so it is made of Unity's own pieces and font, and of shapes drawn here, with none of the game's files.
    /// </summary>
    internal sealed class StartScreen : MonoBehaviour
    {
        // Above everything else.
        private const int SORTING_ORDER = 1100;

        // On the card, whose units are the canvas's: at least 1920 by 1080 of them, whatever the window's shape.
        private const float FOLDER_TOP = 172f;

        // Two columns side by side: what we add at the left, the display and the way to the fixes at the right.
        private const float COLUMN_GAP = 28f;
        private const float COLUMN_WIDTH = (StartPage.WIDTH - COLUMN_GAP) / 2f;
        private const float LEFT = StartPage.PAD;
        private const float RIGHT = LEFT + COLUMN_WIDTH + COLUMN_GAP;
        private const float COLUMNS_TOP = 330f;
        private const float NOTES_TOP = COLUMNS_TOP + 24f;
        private const float FIRST_ROW_TOP = COLUMNS_TOP + 58f;
        private const float SECOND_ROW_TOP = FIRST_ROW_TOP + SwitchRow.HEIGHT + 8f;
        private const float FOOT_TOP = SECOND_ROW_TOP + SwitchRow.HEIGHT + 26f;

        private static readonly Color BACK_TOP = new Color32(12, 20, 24, 255);
        private static readonly Color BACK_BOTTOM = new Color32(4, 5, 6, 255);

        private GameFolder gameFolder;
        private Choices choices;
        private Action keepChoices;
        private Action start;
        private StartPage main;
        private FixesPage fixes;
        private PageRow wayToFixes;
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
            Cursor.visible = true;
            Canvas canvas = UiKit.CreateCanvas("StartScreenCanvas", transform, SORTING_ORDER, true);

            // A card fits a window of any shape: the canvas is never smaller than its 1920 by 1080 either way.
            canvas.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var back = UiKit.CreateRect("Background", canvas.transform).gameObject.AddComponent<RawImage>();
            UiKit.Stretch(back.rectTransform);
            main = new StartPage(
                canvas.transform, "OVERDUE",
                $"Anachronox, played from your own copy of the game. Version {Application.version}", FOOT_TOP);
            back.texture = main.Controls.Gradient(BACK_TOP, BACK_BOTTOM);
            fixes = new FixesPage(canvas.transform, StartSwitches.Fixes(choices), keepChoices, ShowMain);

            main.Controls.Heading("GAME FOLDER", LEFT, FOLDER_TOP);
            folder = new FolderBox(main.Controls, LEFT, FOLDER_TOP + 30f, StartPage.WIDTH, gameFolder, ShowStart);
            main.Add(folder.Controls);
            Selectable[][] columns = { BuildImprovements(), BuildRight() };
            BuildFoot();
            main.Link(columns);
            ShowStart();
            ShowMain();
            StartPage.Choose(
                !folder.IsReady ? folder.Controls[0] : startButton.interactable ? startButton : columns[0][0]);
        }

        private Selectable[] BuildImprovements()
        {
            SwitchGroup group = StartSwitches.Improvements(choices);
            main.Controls.Heading(group.Heading, LEFT, COLUMNS_TOP);
            main.Note(
                "Our additions to the game. Leave them off to play it as it was.", LEFT, NOTES_TOP, COLUMN_WIDTH);
            return new[] { FIRST_ROW_TOP, SECOND_ROW_TOP }.Zip(
                group.Switches, (top, one) => AddSwitch(LEFT, top, one)).ToArray();
        }

        private Selectable[] BuildRight()
        {
            main.Controls.Heading("DISPLAY AND FIXES", RIGHT, COLUMNS_TOP);
            main.Note("How frames are shown, and which of the game's own faults are repaired.", RIGHT, NOTES_TOP,
                COLUMN_WIDTH);
            Selectable sync = AddSwitch(RIGHT, FIRST_ROW_TOP, StartSwitches.Sync(choices));
            wayToFixes = new PageRow(
                main.Controls, RIGHT, SECOND_ROW_TOP, COLUMN_WIDTH, "Fixes",
                "Choose which of the game's own faults are repaired, one by one or all together.", ShowFixes);
            main.Add(wayToFixes.Button);
            return new[] { sync, wayToFixes.Button };
        }

        private Selectable AddSwitch(float left, float top, StartSwitch one) =>
            main.AddSwitch(left, top, COLUMN_WIDTH, one, isOn =>
            {
                one.Set(isOn);
                keepChoices();
            }).Toggle;

        private void BuildFoot()
        {
            const float START_WIDTH = 230f;
            const float QUIT_WIDTH = 150f;
            const float GAP = 14f;
            const float START_LEFT = StartPage.RIGHT - START_WIDTH;
            const float TOP = FOOT_TOP + StartPage.BUTTONS_DOWN;
            (startButton, startLabel) = main.Controls.Primary(
                "Start Game", START_LEFT, TOP, START_WIDTH, StartPage.BUTTON_HEIGHT,
                start != null ? "Start Anachronox." : "There is nothing to start yet: the game is still being written.",
                Leave);
            main.Add(main.Controls.Secondary(
                "Quit", START_LEFT - GAP - QUIT_WIDTH, TOP, QUIT_WIDTH, StartPage.BUTTON_HEIGHT,
                "Leave without playing.", Quit));
            main.Add(startButton);
        }

        private void Update()
        {
            folder.Light();
            HoldPointer();
            Keyboard keyboard = Keyboard.current;
            (main.IsShown ? main : fixes.Page).Frame(Time.unscaledDeltaTime, keyboard);
            if (fixes.Page.IsShown && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                ShowMain();
            }
        }

        // There is no game yet that would do it.
        private static void HoldPointer()
        {
            CursorLockMode wanted = Controls.FreePointer;
            if (Cursor.lockState != wanted)
            {
                Cursor.lockState = wanted;
            }
        }

        private void ShowFixes()
        {
            main.IsShown = false;
            fixes.Page.IsShown = true;
            StartPage.Choose(fixes.First);
        }

        private void ShowMain()
        {
            fixes.Page.IsShown = false;
            main.IsShown = true;
            wayToFixes.State = $"{fixes.On} of {fixes.Count} on";
            StartPage.Choose(wayToFixes.Button);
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

        private void OnDestroy()
        {
            main.Dispose();
            fixes.Page.Dispose();
        }
    }
}
