using System;
using System.Collections.Generic;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;
using Object = UnityEngine.Object;

namespace Overdue.Tools.StartMenu
{
    /// <summary>
    /// The controls the start menu is made of, on its card. They can be walked through with the keys, and each says in
    /// the footer what it does while the pointer is on it or the keys have chosen it.
    /// </summary>
    internal sealed class StartControls : IDisposable
    {
        private readonly List<Object> created = new List<Object>();
        private readonly Font font;

        public StartControls()
        {
            font = UiKit.LoadFont();
            Rounded = RoundedSprite(16, 8f, created);
            Circle = RoundedSprite(32, 32f, created);
        }

        public Sprite Rounded { get; }

        public Sprite Circle { get; }

        /// <summary>What everything is placed on, from its upper left corner.</summary>
        public Transform Card { get; set; }

        /// <summary>The line of the footer that says what a control does.</summary>
        public Text HelpLine { get; set; }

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

        public Text Label(Transform parent, string text, int size, Color color, FontStyle fontStyle = FontStyle.Normal)
        {
            Text label = UiKit.CreateText("Label", parent, font, size, color, TextAnchor.MiddleLeft, fontStyle);
            label.text = text;
            return label;
        }

        public void Heading(string text, float left, float top)
        {
            Text heading = Label(Card, text, 15, TEXT_MUTED, FontStyle.Bold);
            Place(heading.rectTransform, left, top, 400f, 20f);
        }

        /// <summary>The main action: filled with the accent.</summary>
        public (Button Button, Text Label) Primary(
            string label, float x, float y, float width, float height, string help, Action clicked)
        {
            Image back = Shape(label, Card, Color.white, Rounded);
            Place(back.rectTransform, x, y, width, height);
            var button = back.gameObject.AddComponent<Button>();
            Tint(button, back, CYAN, PRIMARY_HOVER, PRIMARY_PRESSED, PRIMARY_HOVER);
            button.onClick.AddListener(() => clicked());
            Text text = Label(back.transform, label, 21, PRIMARY_TEXT, FontStyle.Bold);
            text.alignment = TextAnchor.MiddleCenter;
            UiKit.Stretch(text.rectTransform);
            Help(back.gameObject, help);
            return (button, text);
        }

        /// <summary>The other actions: a raised surface with an edge, the accent only on the edge while chosen.</summary>
        public Button Secondary(
            string label, float x, float y, float width, float height, string help, Action clicked)
        {
            Image edge = Shape(label + " Edge", Card, LINE_STRONG, Rounded);
            Place(edge.rectTransform, x, y, width, height);
            Image back = Shape(label, edge.transform, Color.white, Rounded);
            Inset(back.rectTransform, 1f);
            var button = back.gameObject.AddComponent<Button>();
            Tint(button, back, RAISED, RAISED_HOVER, LINE, RAISED_HOVER);
            button.onClick.AddListener(() => clicked());
            Text text = Label(back.transform, label, 19, TEXT, FontStyle.Bold);
            text.alignment = TextAnchor.MiddleCenter;
            UiKit.Stretch(text.rectTransform);
            Help(back.gameObject, help);
            AddEvent(back.gameObject, EventTriggerType.Select, () => edge.color = CYAN);
            AddEvent(back.gameObject, EventTriggerType.Deselect, () => edge.color = LINE_STRONG);
            return button;
        }

        /// <summary>The footer shows this for the control under the pointer, or for the one chosen by the keys.</summary>
        public void Help(GameObject control, string text)
        {
            AddEvent(control, EventTriggerType.PointerEnter, () => HelpLine.text = text);
            AddEvent(control, EventTriggerType.Select, () => HelpLine.text = text);
        }

        /// <summary>A texture of two pixels, one above the other, that the screen stretches into a shade.</summary>
        public Texture2D Gradient(Color top, Color bottom)
        {
            var texture = new Texture2D(1, 2, TextureFormat.RGBA32, false)
            {
                name = "Start Menu Shade",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            texture.SetPixels(new[] { bottom, top });
            texture.Apply();
            created.Add(texture);
            return texture;
        }
    }
}
