using System;
using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>One place of the box: the nodes of its bug, and a mark for one that sits in a device.</summary>
    internal sealed class BugCell
    {
        public const float SIZE = 50f;

        private readonly Image edge;
        private readonly Button button;
        private readonly HexGlyph glyph;
        private readonly GameObject inUse;
        private string help = string.Empty;

        public BugCell(DebugKit kit, Transform parent, float x, float y, Action clicked)
        {
            edge = Shape("Place", parent, LINE, kit.Rounded, DebugKit.CORNER);
            Place(edge.rectTransform, x, y, SIZE, SIZE);
            Image back = Shape("Inside", edge.transform, Color.white, kit.Rounded, DebugKit.CORNER - 1f);
            Inset(back.rectTransform, 1.5f);
            button = back.gameObject.AddComponent<Button>();
            DebugKit.Quiet(button);

            // A free place is as the panel round it, and only its edge can be seen.
            Tint(button, back, RAISED_HOVER, LINE_STRONG, LINE, RAISED_HOVER, PANEL);
            button.onClick.AddListener(() => clicked());
            kit.Help(back.gameObject, () => help);
            glyph = HexGlyph.Create(edge.transform);
            Place(glyph.rectTransform, 4f, 4f, SIZE - 8f, SIZE - 8f);
            Image mark = Shape("In Use", edge.transform, CYAN, kit.Circle, 4f);
            Place(mark.rectTransform, SIZE - 11f, 3f, 8f, 8f);
            mark.raycastTarget = false;
            inUse = mark.gameObject;
        }

        /// <param name="bug">Null for a free place.</param>
        /// <param name="told">What it says while the pointer is on it.</param>
        public void Show(Bug? bug, bool isChosen, bool isInUse, string told)
        {
            help = told;
            edge.color = isChosen ? CYAN : bug == null ? LINE : LINE_STRONG;
            button.interactable = bug != null;
            glyph.Show(bug);
            inUse.SetActive(isInUse);
        }
    }
}
