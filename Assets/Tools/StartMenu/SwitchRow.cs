using System;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.StartMenu
{
    /// <summary>
    /// A raised row with one choice: its name at the left, a switch at the right that slides. A click anywhere on it
    /// turns it.
    /// </summary>
    internal sealed class SwitchRow
    {
        public const float HEIGHT = 64f;

        private const float SWITCH_SECONDS = 0.12f;
        private const float PAD = 20f;
        private const float TRACK_WIDTH = 56f;
        private const float TRACK_HEIGHT = 30f;
        private const float KNOB = 22f;
        private const float KNOB_GAP = 4f;

        private readonly Image track;
        private readonly Image knob;

        // How far it is turned on, 0 to 1, as it slides.
        private float at;

        public SwitchRow(
            StartControls controls, float left, float top, float width, string title, string help, bool isOn,
            Action<bool> turned)
        {
            Image edge = Shape(title + " Edge", controls.Card, LINE, controls.Rounded);
            Place(edge.rectTransform, left, top, width, HEIGHT);
            Image row = Shape(title, edge.transform, Color.white, controls.Rounded);
            Inset(row.rectTransform, 1f);
            Text name = controls.Label(row.transform, title, 21, TEXT, FontStyle.Bold);
            const float INSIDE = HEIGHT - 2f;
            Place(name.rectTransform, PAD, (INSIDE - 28f) / 2f, width - TRACK_WIDTH - 2.7f * PAD, 28f);

            track = Shape("Switch", row.transform, SWITCH_OFF, controls.Circle, TRACK_HEIGHT / 2f);
            Place(track.rectTransform, width - 2f - PAD - TRACK_WIDTH, (INSIDE - TRACK_HEIGHT) / 2f, TRACK_WIDTH,
                TRACK_HEIGHT);
            knob = Shape("Knob", track.transform, TEXT_MUTED, controls.Circle, KNOB / 2f);
            RectTransform place = knob.rectTransform;
            place.anchorMin = place.anchorMax = place.pivot = new Vector2(0f, 0.5f);
            place.sizeDelta = new Vector2(KNOB, KNOB);

            Toggle = row.gameObject.AddComponent<Toggle>();
            Tint(Toggle, row, RAISED, RAISED_HOVER, RAISED_HOVER, RAISED_HOVER);
            Toggle.isOn = isOn;
            at = isOn ? 1f : 0f;
            Show();
            Toggle.onValueChanged.AddListener(value => turned(value));
            controls.Help(row.gameObject, help);
        }

        public Toggle Toggle { get; }

        /// <summary>Slides on, once a frame.</summary>
        public void Slide(float seconds)
        {
            float target = Toggle.isOn ? 1f : 0f;
            if (!Mathf.Approximately(at, target))
            {
                at = Mathf.MoveTowards(at, target, seconds / SWITCH_SECONDS);
                Show();
            }
        }

        private void Show()
        {
            track.color = Color.Lerp(SWITCH_OFF, CYAN, at);
            knob.color = Color.Lerp(TEXT_MUTED, PRIMARY_TEXT, at);
            knob.rectTransform.anchoredPosition =
                new Vector2(Mathf.Lerp(KNOB_GAP, TRACK_WIDTH - KNOB - KNOB_GAP, at), 0f);
        }
    }
}
