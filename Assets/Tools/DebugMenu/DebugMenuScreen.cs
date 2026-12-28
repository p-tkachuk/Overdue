using System;
using System.Collections.Generic;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>
    /// The window of the debug menu, over the game: its three pages, their tabs, and a line that says what the control
    /// under the pointer does and what came of a change.
    /// </summary>
    internal sealed class DebugMenuScreen : MonoBehaviour
    {
        // Above all pictures of the game, below the start menu.
        private const int SORTING_ORDER = 120;
        private const float MARGIN = 28f;
        private const float HEADER = 82f;
        private const float FOOTER = 50f;
        private const float WINDOW_WIDTH = DebugPage.WIDTH + 2f * MARGIN;
        private const float WINDOW_HEIGHT = HEADER + DebugPage.HEIGHT + FOOTER + 20f;

        private const string IDLE_HINT = "Point at anything to see what it does.";

        private const string IN_A_BATTLE =
            "In a battle only hit points, NRG, bouge, bonuses, world skills, money and items can change.";

        private static readonly (string Name, float Width)[] TABS =
        {
            ("Characters", 150f), ("Inventory", 140f), ("MysTech", 130f),
        };

        private readonly DebugDesk desk = new DebugDesk();
        private readonly List<DebugPage> pages = new List<DebugPage>();
        private readonly List<DebugButton> tabs = new List<DebugButton>();

        private DebugKit kit;

        // Only the canvas goes off when the menu closes: to make all its objects active again takes several times as long
        // as to show them.
        private Canvas canvas;
        private GraphicRaycaster raycaster;
        private Text footer;
        private Text notice;
        private int page;
        private bool wasTyping;
        private string hint;

        public bool IsOpen { get; private set; }

        /// <summary>The menu, closed.</summary>
        public static DebugMenuScreen Create(Transform parent)
        {
            var holder = new GameObject("Debug Menu");
            holder.transform.SetParent(parent, false);
            var screen = holder.AddComponent<DebugMenuScreen>();
            screen.Build();
            return screen;
        }

        public void Open(PlayedStory play)
        {
            desk.Begin(play);
            hint = null;
            wasTyping = false;
            notice.text = play.IsInBattle ? IN_A_BATTLE : string.Empty;
            foreach (DebugPage one in pages)
            {
                one.Begin();
            }

            IsOpen = canvas.enabled = raycaster.enabled = true;
            Show(page);
            Step(null, 0f);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            // A box that is left tells what was typed, and that is for the story that is still here.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            IsOpen = canvas.enabled = raycaster.enabled = false;
            desk.Begin(null);
        }

        /// <summary>One frame of the open menu. Escape can close it.</summary>
        /// <param name="keyboard">Null for none.</param>
        public void Step(Keyboard keyboard, float seconds)
        {
            // Escape in a box only leaves the box, which has given up the keys by now or does so later in this frame.
            bool isTyping = IsTyping();
            if (keyboard != null && !isTyping && !wasTyping)
            {
                if (keyboard.escapeKey.wasPressedThisFrame && !pages[page].GoBack())
                {
                    Close();
                    return;
                }

                for (int index = 0; index < pages.Count; index++)
                {
                    if (keyboard[Key.Digit1 + index].wasPressedThisFrame)
                    {
                        Show(index);
                    }
                }
            }

            wasTyping = isTyping;
            if (desk.TakeStale())
            {
                pages[page].Refresh();
            }

            pages[page].Tick();
            desk.Pass(seconds);
            ShowFooter();
        }

        private void Build()
        {
            kit = new DebugKit(text => hint = text);
            canvas = UiKit.CreateCanvas("Debug Menu", transform, SORTING_ORDER, true);
            canvas.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            raycaster = canvas.GetComponent<GraphicRaycaster>();
            canvas.enabled = raycaster.enabled = false;

            // The game shows through, darker, and takes no click.
            Image shade = UiKit.CreateImage("Shade", canvas.transform, new Color(0f, 0.01f, 0.02f, 0.62f), true);
            UiKit.Stretch(shade.rectTransform);
            Image edge = Shape("Window", canvas.transform, LINE_STRONG, kit.Rounded);
            RectTransform frame = edge.rectTransform;
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
            frame.sizeDelta = new Vector2(WINDOW_WIDTH, WINDOW_HEIGHT);
            Image back = Shape("Surface", frame, new Color32(8, 12, 15, 250), kit.Rounded);
            Inset(back.rectTransform, 1f);
            Brackets(frame);

            BuildHeader(back.transform);
            BuildPages(back.transform);
            BuildFooter(back.transform);
        }

        private void BuildHeader(Transform window)
        {
            kit.Label(window, "DEBUG", 30, TEXT, MARGIN, 18f, 130f, 44f, FontStyle.Bold);
            Place(Shape("Accent", window, CYAN, null).rectTransform, MARGIN, 62f, 40f, 3f);
            float left = MARGIN + 150f;
            for (int index = 0; index < TABS.Length; index++)
            {
                int shown = index;
                (string name, float width) = TABS[index];
                tabs.Add(kit.Button(
                    window, name, left, 20f, width, $"This page. Its key is {index + 1}.", () => Show(shown), 42f, 18));
                left += width + 10f;
            }

            float right = WINDOW_WIDTH - MARGIN;
            kit.Button(window, "×", right - 42f, 20f, 40f, "Closes the menu and lets the game go on.", Close, 40f, 22);
            notice = kit.Label(
                window, string.Empty, 15, ERROR, left + 20f, 20f, right - 62f - left - 20f, 42f,
                alignment: TextAnchor.MiddleRight);
        }

        private void BuildPages(Transform window)
        {
            var create = new Func<RectTransform, DebugPage>[]
            {
                room => new CharactersPage(desk, kit, room),
                room => new InventoryPage(desk, kit, room),
                room => new MystechPage(desk, kit, room),
            };
            for (int index = 0; index < TABS.Length; index++)
            {
                RectTransform room = UiKit.CreateRect(TABS[index].Name, window);
                Place(room, MARGIN, HEADER, DebugPage.WIDTH, DebugPage.HEIGHT);
                pages.Add(create[index](room));
                room.gameObject.SetActive(false);
            }
        }

        private void BuildFooter(Transform window)
        {
            const float KEYS_WIDTH = 398f;
            float top = HEADER + DebugPage.HEIGHT + 14f;
            footer = kit.Label(window, string.Empty, 16, TEXT_MUTED, MARGIN, top, DebugPage.WIDTH - 420f, 40f);
            kit.Label(
                window, "Esc closes      1  2  3  choose the page", 14, TEXT_FAINT,
                WINDOW_WIDTH - MARGIN - KEYS_WIDTH - 2f, top, KEYS_WIDTH, 40f, alignment: TextAnchor.MiddleRight);
        }

        private void Show(int shown)
        {
            page = shown;
            for (int index = 0; index < pages.Count; index++)
            {
                pages[index].Root.gameObject.SetActive(index == page);
                tabs[index].IsChosen = index == page;
            }

            desk.Invalidate();
        }

        private void ShowFooter()
        {
            string text = desk.Report ?? hint ?? IDLE_HINT;
            if (footer.text != text)
            {
                footer.text = text;
            }

            footer.color = desk.Report == null ? TEXT_MUTED : desk.IsProblem ? ERROR : CYAN;
        }

        private static bool IsTyping()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return selected != null && selected.TryGetComponent(out InputField field) && field.isFocused;
        }

        private void OnDestroy() => kit?.Dispose();
    }
}
