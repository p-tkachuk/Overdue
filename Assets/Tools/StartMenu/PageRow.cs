using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.StartMenu
{
    /// <summary>
    /// A raised row like that of a switch which leads to another page: its name at the left, and at the right how it
    /// stands there. A click anywhere on it goes there.
    /// </summary>
    internal sealed class PageRow
    {
        private const float PAD = 20f;
        private const float STATE_WIDTH = 220f;
        private const string ONWARD = "   \u203a";

        private readonly Text state;

        public PageRow(
            StartControls controls, float left, float top, float width, string title, string help, Action opened)
        {
            Image edge = Shape(title + " Edge", controls.Card, LINE, controls.Rounded);
            Place(edge.rectTransform, left, top, width, SwitchRow.HEIGHT);
            Image row = Shape(title, edge.transform, Color.white, controls.Rounded);
            Inset(row.rectTransform, 1f);
            const float INSIDE = SwitchRow.HEIGHT - 2f;
            const float LINE_HEIGHT = 28f;
            Text name = controls.Label(row.transform, title, 21, TEXT, FontStyle.Bold);
            Place(name.rectTransform, PAD, (INSIDE - LINE_HEIGHT) / 2f, width - STATE_WIDTH - 2f * PAD, LINE_HEIGHT);
            state = controls.Label(row.transform, string.Empty, 19, TEXT_MUTED);
            state.alignment = TextAnchor.MiddleRight;
            Place(state.rectTransform, width - 2f - PAD - STATE_WIDTH, (INSIDE - LINE_HEIGHT) / 2f, STATE_WIDTH,
                LINE_HEIGHT);

            Button = row.gameObject.AddComponent<Button>();
            Tint(Button, row, RAISED, RAISED_HOVER, LINE, RAISED_HOVER);
            Button.onClick.AddListener(() => opened());
            controls.Help(row.gameObject, help);
            AddEvent(row.gameObject, EventTriggerType.Select, () => edge.color = CYAN);
            AddEvent(row.gameObject, EventTriggerType.Deselect, () => edge.color = LINE);
        }

        public Button Button { get; }

        /// <summary>How it stands on the other page.</summary>
        public string State
        {
            set => state.text = value + ONWARD;
        }
    }
}
