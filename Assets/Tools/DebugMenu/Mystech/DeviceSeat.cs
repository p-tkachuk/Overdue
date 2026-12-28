using System;
using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>A slot or a node of a device: the bug in it, and a cross that takes it out.</summary>
    internal sealed class DeviceSeat
    {
        private const float CROSS = 22f;

        private readonly Image edge;
        private readonly Button button;
        private readonly HexGlyph glyph;
        private readonly Text word;
        private readonly GameObject cross;
        private string help;

        /// <param name="isRound">As a node is.</param>
        public DeviceSeat(
            DebugKit kit, Transform parent, float x, float y, float width, float height, bool isRound, Action clicked,
            Action cleared)
        {
            Sprite sprite = isRound ? kit.Circle : kit.Rounded;
            float corner = isRound ? width / 2f : DebugKit.CORNER;
            edge = Shape("Seat", parent, LINE_STRONG, sprite, corner);
            Place(edge.rectTransform, x, y, width, height);
            Image back = Shape("Inside", edge.transform, Color.white, sprite, corner - 2f);
            Inset(back.rectTransform, 2f);
            button = back.gameObject.AddComponent<Button>();
            DebugKit.Quiet(button);
            Tint(button, back, FIELD, RAISED_HOVER, LINE, FIELD, FIELD);
            button.onClick.AddListener(() => clicked());
            kit.Help(back.gameObject, () => help);
            glyph = HexGlyph.Create(edge.transform);
            float size = height - (isRound ? 22f : 12f);
            Place(glyph.rectTransform, (width - size) / 2f, (height - size) / 2f, size, size);
            word = kit.Label(
                edge.transform, string.Empty, 13, TEXT_FAINT, 0f, 0f, width, height, alignment: TextAnchor.MiddleCenter);
            DebugButton made = kit.Button(
                edge.transform, "×", width - (isRound ? 20f : 18f), isRound ? 0f : -6f, CROSS,
                "Takes the bug out, or closes an empty slot.", cleared, CROSS, 14);
            cross = made.Rect.gameObject;
        }

        /// <param name="bug">Null for none.</param>
        /// <param name="rim">The colour of its edge.</param>
        /// <param name="text">What stands there while there is no bug.</param>
        /// <param name="told">What it says while the pointer is on it.</param>
        public void Show(Bug? bug, Color rim, string text, bool isEnabled, bool canClear, string told)
        {
            edge.color = rim;
            help = told;
            button.interactable = isEnabled;
            glyph.Show(bug);
            word.text = bug == null ? text : string.Empty;
            cross.SetActive(canClear);
        }
    }
}
