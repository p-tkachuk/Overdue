using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;
using Object = UnityEngine.Object;

namespace Overdue.Tools.Interface
{
    /// <summary>
    /// The controls the debug menu is made of, in the look of <see cref="Style"/>. Every one tells what it does while the
    /// pointer is on it, and none takes the selection, so that no key of the game's moves through them.
    /// </summary>
    internal sealed class DebugKit : IDisposable
    {
        public const float CONTROL_HEIGHT = 36f;
        public const float CORNER = 6f;

        private readonly List<Object> created = new List<Object>();
        private readonly Font font;

        /// <param name="hint">Takes what the control under the pointer does; null as the pointer leaves it.</param>
        public DebugKit(Action<string> hint)
        {
            Hint = hint;
            font = UiKit.LoadFont();
            Rounded = RoundedSprite(16, 8f, created);
            Circle = RoundedSprite(64, 64f, created);
        }

        public Sprite Rounded { get; }

        public Sprite Circle { get; }

        public Action<string> Hint { get; }

        public void Dispose()
        {
            foreach (Object one in created)
            {
                if (one != null)
                {
                    Object.Destroy(one);
                }
            }

            created.Clear();
        }

        public Text Label(
            Transform parent, string text, int size, Color color, float x, float y, float width, float height,
            FontStyle style = FontStyle.Normal, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            Text label = UiKit.CreateText("Label", parent, font, size, color, alignment, style);
            label.text = text;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            // One line that ends where its box does, however long a name is.
            label.verticalOverflow = VerticalWrapMode.Truncate;
            Place(label.rectTransform, x, y, width, height);
            return label;
        }

        /// <summary>Shows a text on a label's one line, cut off with dots where it is longer than that.</summary>
        public static void Fit(Text label, string text)
        {
            const string DOTS = "…";
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.text = text;
            float room = label.rectTransform.sizeDelta.x;
            float wide = string.IsNullOrEmpty(text) ? 0f : label.preferredWidth;
            // Close by the average letter, then one by one.
            int length = wide > room ? Mathf.Min(text.Length - 1, Mathf.CeilToInt(text.Length * room / wide)) : 0;
            for (; length > 0; length--)
            {
                label.text = text.Substring(0, length).TrimEnd(' ', ',', '.', '(') + DOTS;
                if (label.preferredWidth <= room)
                {
                    break;
                }
            }
        }

        /// <summary>A small heading over a group of controls.</summary>
        public Text Heading(Transform parent, string text, float x, float y, float width) =>
            Label(parent, text, 14, TEXT_MUTED, x, y, width, 20f, FontStyle.Bold);

        /// <summary>A bordered surface; what is in it is placed from its upper left corner.</summary>
        public RectTransform Panel(Transform parent, float x, float y, float width, float height, Color surface)
        {
            Image edge = Shape("Panel Edge", parent, LINE, Rounded, CORNER + 2f);
            Place(edge.rectTransform, x, y, width, height);
            Image inside = Shape("Panel", edge.transform, surface, Rounded, CORNER + 1f);
            Inset(inside.rectTransform, 1f);
            return inside.rectTransform;
        }

        public DebugButton Button(
            Transform parent, string label, float x, float y, float width, string help, Action clicked,
            float height = CONTROL_HEIGHT, int size = 16)
        {
            Image edge = Shape(label + " Edge", parent, LINE_STRONG, Rounded, CORNER);
            Place(edge.rectTransform, x, y, width, height);
            Image back = Shape(label, edge.transform, Color.white, Rounded, CORNER - 1f);
            Inset(back.rectTransform, 1f);
            var button = back.gameObject.AddComponent<Button>();
            Quiet(button);
            Tint(button, back, RAISED, RAISED_HOVER, LINE, RAISED);
            Text text = Label(back.transform, label, size, TEXT, 0f, 0f, 0f, 0f, FontStyle.Bold, TextAnchor.MiddleCenter);
            Inset(text.rectTransform, 0f);
            Help(back.gameObject, help);
            button.onClick.AddListener(() => clicked());
            return new DebugButton(button, text, edge);
        }

        /// <summary>A small button that goes on for as long as it is held.</summary>
        public DebugButton Stepper(
            Transform parent, string label, float x, float y, float size, string help, Action step)
        {
            DebugButton made = Button(parent, label, x, y, size, help, () => { }, size, 18);
            made.Button.gameObject.AddComponent<HeldButton>().Step = step;
            return made;
        }

        public DebugSwitch Switch(Transform parent, float x, float y, string help, Action<bool> turned)
        {
            Image track = Shape("Switch", parent, SWITCH_OFF, Circle, 12f);
            Place(track.rectTransform, x, y, DebugSwitch.WIDTH, DebugSwitch.HEIGHT);
            Image knob = Shape("Knob", track.transform, TEXT_MUTED, Circle, 9f);
            knob.raycastTarget = false;
            var button = track.gameObject.AddComponent<Button>();
            Quiet(button);
            button.transition = Selectable.Transition.None;
            Help(track.gameObject, help);
            var made = new DebugSwitch(button, track, knob);
            button.onClick.AddListener(() => turned(!made.IsOn));
            return made;
        }

        /// <summary>A box to type in. It tells what was typed as it changes, or once it is entered or left.</summary>
        public InputField Field(
            Transform parent, float x, float y, float width, string placeholder, string help, Action<string> changed,
            bool isToldAtEnd, float height = CONTROL_HEIGHT)
        {
            Image edge = Shape("Field Edge", parent, LINE_STRONG, Rounded, CORNER);
            Place(edge.rectTransform, x, y, width, height);
            Image back = Shape("Field", edge.transform, Color.white, Rounded, CORNER - 1f);
            Inset(back.rectTransform, 1f);
            Text typed = Label(back.transform, string.Empty, 16, TEXT, 0f, 0f, 0f, 0f);
            // An input field scrolls its own text along.
            typed.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(typed);
            Text empty = Label(back.transform, placeholder, 16, TEXT_FAINT, 0f, 0f, 0f, 0f);
            Stretch(empty);
            var field = back.gameObject.AddComponent<InputField>();
            Quiet(field);
            field.textComponent = typed;
            field.placeholder = empty;
            field.caretColor = CYAN;
            field.customCaretColor = true;
            field.caretWidth = 2;
            field.selectionColor = new Color(0f, 0.88f, 0.94f, 0.3f);
            field.lineType = InputField.LineType.SingleLine;
            Tint(field, back, FIELD, FIELD, FIELD, FIELD);
            Help(back.gameObject, help);
            AddEvent(back.gameObject, EventTriggerType.Select, () => edge.color = CYAN);
            AddEvent(back.gameObject, EventTriggerType.Deselect, () => edge.color = LINE_STRONG);
            if (isToldAtEnd)
            {
                field.onEndEdit.AddListener(text => changed(text));
            }
            else
            {
                field.onValueChanged.AddListener(text => changed(text));
            }

            return field;
        }

        public Slider Slider(Transform parent, float x, float y, float width, string help, Action<float> moved)
        {
            const float THICK = 6f;
            const float KNOB = 18f;
            // The whole height takes the pointer, not only the thin line.
            Image area = UiKit.CreateImage("Slider", parent, Color.clear, true);
            Place(area.rectTransform, x, y, width, CONTROL_HEIGHT);
            // The slider stretches the fill over its parent's height, which is therefore as thin as the line.
            Image track = Line(area.transform, SWITCH_OFF, THICK);
            Image fill = Shape("Fill", track.transform, CYAN, Circle, THICK / 2f);
            Inset(fill.rectTransform, 0f);
            RectTransform knobArea = UiKit.CreateRect("Knob Area", area.transform);
            UiKit.Stretch(knobArea);
            knobArea.offsetMin = new Vector2(KNOB / 2f, 0f);
            knobArea.offsetMax = new Vector2(-KNOB / 2f, 0f);
            Image knob = Shape("Knob", knobArea, Color.white, Circle, KNOB / 2f);
            knob.rectTransform.sizeDelta = new Vector2(KNOB, KNOB - CONTROL_HEIGHT);

            var slider = area.gameObject.AddComponent<Slider>();
            Quiet(slider);
            Tint(slider, knob, TEXT, Color.white, CYAN, TEXT);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = knob.rectTransform;
            slider.wholeNumbers = true;
            track.raycastTarget = fill.raycastTarget = false;
            Help(area.gameObject, help);
            slider.onValueChanged.AddListener(value => moved(value));
            return slider;
        }

        /// <summary>The line under the pointer says what the control does.</summary>
        public void Help(GameObject control, string text) => Help(control, () => text);

        public void Help(GameObject control, Func<string> text)
        {
            // Not an EventTrigger, which would keep the wheel from the list that the control is in.
            var hover = control.AddComponent<HoverHint>();
            hover.Told = Hint;
            hover.Text = text;
        }

        /// <summary>Keeps a control from being chosen by a click and walked to with the keys.</summary>
        public static void Quiet(Selectable control)
        {
            Navigation navigation = control.navigation;
            navigation.mode = Navigation.Mode.None;
            control.navigation = navigation;
        }

        private static void Stretch(Text text)
        {
            UiKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(10f, 0f);
            text.rectTransform.offsetMax = new Vector2(-10f, 0f);
        }

        // Across its parent, in the middle of its height.
        private Image Line(Transform parent, Color color, float thick)
        {
            Image line = Shape("Line", parent, color, Circle, thick / 2f);
            line.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            line.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            line.rectTransform.sizeDelta = new Vector2(0f, thick);
            line.rectTransform.anchoredPosition = Vector2.zero;
            return line;
        }
    }

    internal sealed class DebugButton
    {
        private readonly Text label;
        private readonly Image edge;

        public DebugButton(Button button, Text label, Image edge)
        {
            Button = button;
            this.label = label;
            this.edge = edge;
        }

        public Button Button { get; }

        public RectTransform Rect => edge.rectTransform;

        public string Label
        {
            set => label.text = value;
        }

        public bool IsShown
        {
            set => edge.gameObject.SetActive(value);
        }

        public bool IsEnabled
        {
            set
            {
                Button.interactable = value;
                label.color = value ? TEXT : TEXT_FAINT;
            }
        }

        /// <summary>Whether the button is the one chosen of its group: lit in the accent.</summary>
        public bool IsChosen
        {
            set
            {
                edge.color = value ? CYAN : LINE_STRONG;
                label.color = value ? CYAN : Button.interactable ? TEXT : TEXT_FAINT;
            }
        }
    }

    internal sealed class DebugSwitch
    {
        public const float WIDTH = 46f;
        public const float HEIGHT = 24f;

        private const float KNOB = 18f;

        private readonly Button button;
        private readonly Image track;
        private readonly Image knob;

        public DebugSwitch(Button button, Image track, Image knob)
        {
            this.button = button;
            this.track = track;
            this.knob = knob;
        }

        public bool IsOn { get; private set; }

        public void Show(bool isOn, bool isEnabled)
        {
            IsOn = isOn;
            button.interactable = isEnabled;
            float dim = isEnabled ? 1f : 0.45f;
            track.color = isOn ? Color.Lerp(SWITCH_OFF, CYAN, dim) : SWITCH_OFF;
            knob.color = isOn ? PRIMARY_TEXT : isEnabled ? TEXT_MUTED : TEXT_FAINT;
            Place(knob.rectTransform, isOn ? WIDTH - KNOB - 3f : 3f, 3f, KNOB, KNOB);
        }
    }

    /// <summary>Does its step as the button goes down, and again and again after a moment for as long as it is held.</summary>
    internal sealed class HeldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float FIRST_SECONDS = 0.4f;
        private const float NEXT_SECONDS = 0.06f;

        private float? left;

        public Action Step { get; set; }

        public void OnPointerDown(PointerEventData pointer)
        {
            if (pointer.button == PointerEventData.InputButton.Left && GetComponent<Button>().interactable)
            {
                left = FIRST_SECONDS;
                Step();
            }
        }

        public void OnPointerUp(PointerEventData pointer) => left = null;

        public void OnPointerExit(PointerEventData pointer) => left = null;

        private void OnDisable() => left = null;

        private void Update()
        {
            if (left is float wait)
            {
                left = wait - Time.unscaledDeltaTime;
                if (left <= 0f)
                {
                    left = GetComponent<Button>().interactable ? NEXT_SECONDS : (float?)null;
                    Step();
                }
            }
        }
    }

    /// <summary>Tells what a control does while the pointer is on it.</summary>
    internal sealed class HoverHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private bool isOver;

        public Action<string> Told { get; set; }

        public Func<string> Text { get; set; }

        public void OnPointerEnter(PointerEventData pointer)
        {
            isOver = true;
            Told(Text());
        }

        public void OnPointerExit(PointerEventData pointer) => Leave();

        // A control that goes away under the pointer is not told of its leaving.
        private void OnDisable() => Leave();

        private void Leave()
        {
            if (isOver)
            {
                isOver = false;
                Told(null);
            }
        }
    }
}
