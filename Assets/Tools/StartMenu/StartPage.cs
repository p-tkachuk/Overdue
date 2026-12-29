using System;
using System.Collections.Generic;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.StartMenu
{
    /// <summary>
    /// One page of the start menu: a card in the middle of the screen, dark layered surfaces with thin borders, with a
    /// title at its head and a line of help at its foot. The accent marks only the main action, the choice and what is
    /// on. The keys go round its controls in the order in which they were added.
    /// </summary>
    internal sealed class StartPage : IDisposable
    {
        /// <summary>The empty border of the card, in the canvas's units, and the width between them.</summary>
        public const float PAD = 44f;
        public const float WIDTH = CARD_WIDTH - 2f * PAD;

        /// <summary>The right end of what is on the card, and how far down its foot has the buttons.</summary>
        public const float RIGHT = CARD_WIDTH - PAD;
        public const float BUTTONS_DOWN = 32f;
        public const float BUTTON_HEIGHT = 56f;

        private const float CARD_WIDTH = 1560f;
        private const float FOOT_HEIGHT = 136f;

        private readonly GameObject card;
        private readonly List<Selectable> order = new List<Selectable>();
        private readonly List<SwitchRow> switches = new List<SwitchRow>();

        /// <param name="footTop">Where the foot begins, counted from the top of the card.</param>
        public StartPage(Transform canvas, string title, string about, float footTop)
        {
            Controls = new StartControls();
            card = BuildCard(canvas, title, footTop + FOOT_HEIGHT);
            BuildHead(title, about);
            Place(Shape("Divider", Controls.Card, LINE, null).rectTransform, PAD, footTop, WIDTH, 1f);
            Text help = Controls.Label(Controls.Card, string.Empty, 16, TEXT_FAINT);
            help.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(help.rectTransform, PAD, footTop + 30f, 980f, 60f);
            Controls.HelpLine = help;
        }

        /// <summary>Makes the controls of the page.</summary>
        public StartControls Controls { get; }

        public bool IsShown
        {
            get => card.activeSelf;
            set => card.SetActive(value);
        }

        /// <summary>A line of small letters that says what stands below it.</summary>
        public void Note(string about, float left, float top, float width)
        {
            Text note = Controls.Label(Controls.Card, about, 17, TEXT_FAINT);
            Place(note.rectTransform, left, top, width, 24f);
        }

        /// <summary>The next controls for the keys.</summary>
        public void Add(IEnumerable<Selectable> controls) => order.AddRange(controls);

        /// <summary>The next control for the keys.</summary>
        public void Add(Selectable control) => order.Add(control);

        /// <param name="turned">Asked when the player turns the switch.</param>
        public SwitchRow AddSwitch(float left, float top, float width, StartSwitch one, Action<bool> turned)
        {
            var row = new SwitchRow(Controls, left, top, width, one.Title, one.Help, one.IsOn(), turned);
            switches.Add(row);
            Add(row.Toggle);
            return row;
        }

        /// <summary>
        /// Has the arrows go round all controls. Between columns that stand side by side, left and right go to the one
        /// beside it instead, or to the last where there is none.
        /// </summary>
        /// <param name="columns">From the left, each from its top.</param>
        public void Link(params IReadOnlyList<Selectable>[] columns)
        {
            for (int index = 0; index < order.Count; index++)
            {
                Navigation navigation = order[index].navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnUp = navigation.selectOnLeft = order[(index + order.Count - 1) % order.Count];
                navigation.selectOnDown = navigation.selectOnRight = order[(index + 1) % order.Count];
                order[index].navigation = navigation;
            }

            for (int column = 1; column < columns.Length; column++)
            {
                IReadOnlyList<Selectable> left = columns[column - 1];
                IReadOnlyList<Selectable> right = columns[column];
                for (int row = 0; row < Mathf.Max(left.Count, right.Count); row++)
                {
                    Selectable one = left[Mathf.Min(row, left.Count - 1)];
                    Selectable other = right[Mathf.Min(row, right.Count - 1)];
                    LinkBeside(one, other, row < left.Count, row < right.Count);
                }
            }
        }

        /// <summary>One frame while the page is shown: its switches slide, and Tab goes on.</summary>
        /// <param name="keyboard">Null when there is none.</param>
        public void Frame(float seconds, Keyboard keyboard)
        {
            switches.ForEach(row => row.Slide(seconds));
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
                    Choose(next);
                    return;
                }
            }
        }

        /// <summary>Gives the keys to a control.</summary>
        public static void Choose(Selectable control)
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

        public void Dispose() => Controls.Dispose();

        private static void LinkBeside(Selectable left, Selectable right, bool isFromLeft, bool isFromRight)
        {
            if (isFromLeft)
            {
                Navigation navigation = left.navigation;
                navigation.selectOnRight = right;
                left.navigation = navigation;
            }

            if (isFromRight)
            {
                Navigation navigation = right.navigation;
                navigation.selectOnLeft = left;
                right.navigation = navigation;
            }
        }

        // A darker edge round the card, then its surface.
        private GameObject BuildCard(Transform canvas, string name, float height)
        {
            Image edge = Shape("Card " + name, canvas, Color.black, Controls.Rounded);
            edge.rectTransform.anchorMin = edge.rectTransform.anchorMax = edge.rectTransform.pivot =
                new Vector2(0.5f, 0.5f);
            edge.rectTransform.sizeDelta = new Vector2(CARD_WIDTH + 2f, height + 2f);
            Image surface = Shape("Surface", edge.transform, PANEL, Controls.Rounded);
            Inset(surface.rectTransform, 1f);
            Image rim = Shape("Rim", surface.transform, LINE, Controls.Rounded);
            Inset(rim.rectTransform, 0f);
            Image inside = Shape("Inside", rim.transform, PANEL, Controls.Rounded);
            Inset(inside.rectTransform, 1f);
            Brackets(edge.rectTransform);
            Controls.Card = surface.transform;
            return edge.gameObject;
        }

        private void BuildHead(string title, string about)
        {
            Text name = Controls.Label(Controls.Card, title, 46, TEXT, FontStyle.Bold);
            Place(name.rectTransform, PAD, 34f, 400f, 56f);
            Text line = Controls.Label(Controls.Card, about, 19, TEXT_MUTED);
            Place(line.rectTransform, PAD, 92f, WIDTH, 26f);

            // The accent under the title, short; then the divider across.
            Place(Shape("Accent", Controls.Card, CYAN, null).rectTransform, PAD, 130f, 56f, 3f);
            Place(Shape("Divider", Controls.Card, LINE, null).rectTransform, PAD, 145f, WIDTH, 1f);
        }
    }
}
