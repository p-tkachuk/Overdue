using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Overdue.Tools.Interface
{
    /// <summary>
    /// The look of the screens we add (the start menu and the debug menu): dark layered surfaces with thin borders, drawn
    /// here without any of the game's files; one accent marks only the main action, the choice and what is on.
    /// </summary>
    internal static class Style
    {
        // The accent.
        public static readonly Color CYAN = new Color32(0, 224, 240, 255);
        public static readonly Color DIM_CYAN = new Color32(14, 110, 120, 255);

        // The rest of the palette.
        public static readonly Color PANEL = new Color32(14, 20, 24, 255);
        public static readonly Color FIELD = new Color32(9, 13, 16, 255);
        public static readonly Color ERROR = new Color32(255, 110, 92, 255);
        public static readonly Color RAISED = new Color32(19, 27, 32, 255);
        public static readonly Color RAISED_HOVER = new Color32(25, 36, 42, 255);
        public static readonly Color LINE = new Color32(32, 44, 51, 255);
        public static readonly Color LINE_STRONG = new Color32(46, 62, 71, 255);
        public static readonly Color TEXT = new Color32(222, 230, 234, 255);
        public static readonly Color TEXT_MUTED = new Color32(138, 154, 163, 255);
        public static readonly Color TEXT_FAINT = new Color32(92, 108, 117, 255);
        public static readonly Color PRIMARY_HOVER = new Color32(80, 236, 246, 255);
        public static readonly Color PRIMARY_PRESSED = new Color32(0, 170, 184, 255);
        public static readonly Color PRIMARY_TEXT = new Color32(3, 16, 20, 255);
        public static readonly Color DISABLED = new Color32(24, 32, 37, 255);
        public static readonly Color SWITCH_OFF = new Color32(38, 51, 58, 255);

        private const float RADIUS = 10f;

        /// <summary>
        /// A filled shape; rounded when a sprite is given, which is laid in nine parts so that its corners keep this
        /// radius in canvas units.
        /// </summary>
        public static Image Shape(string name, Transform parent, Color color, Sprite sprite, float corner = RADIUS)
        {
            Image image = UiKit.CreateImage(name, parent, color, sprite != null);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = sprite.border.x / corner;
            }

            return image;
        }

        /// <summary>Places a rect from its parent's upper left corner, in canvas units.</summary>
        public static void Place(RectTransform rect, float x, float y, float width, float height) =>
            UiKit.PlaceFromTopLeft(rect, x, y, width, height);

        public static void Inset(RectTransform rect, float by)
        {
            UiKit.Stretch(rect);
            rect.offsetMin = new Vector2(by, by);
            rect.offsetMax = new Vector2(-by, -by);
        }

        public static void Tint(
            Selectable control, Graphic graphic, Color normal, Color bright, Color pressed, Color selected,
            Color? disabled = null)
        {
            graphic.color = Color.white;
            control.targetGraphic = graphic;
            ColorBlock colors = control.colors;
            colors.normalColor = normal;
            colors.highlightedColor = bright;
            colors.selectedColor = selected;
            colors.pressedColor = pressed;
            colors.disabledColor = disabled ?? DISABLED;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            control.colors = colors;
        }

        public static void AddEvent(GameObject control, EventTriggerType type, Action action)
        {
            if (!control.TryGetComponent(out EventTrigger trigger))
            {
                trigger = control.AddComponent<EventTrigger>();
            }

            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        /// <summary>Thin brackets at a card's four corners, in the accent.</summary>
        public static void Brackets(RectTransform target)
        {
            const float LENGTH = 22f;
            const float THICK = 2f;
            const float OUT = 8f;
            foreach (Vector2 corner in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one })
            {
                var sign = new Vector2(corner.x == 0f ? 1f : -1f, corner.y == 0f ? 1f : -1f);
                for (int part = 0; part < 2; part++)
                {
                    RectTransform bar = Shape("Bracket", target, DIM_CYAN, null).rectTransform;
                    bar.anchorMin = bar.anchorMax = corner;
                    bar.pivot = new Vector2(corner.x, corner.y);
                    bar.anchoredPosition = -sign * OUT;
                    bar.sizeDelta = part == 0 ? new Vector2(LENGTH, THICK) : new Vector2(THICK, LENGTH);
                }
            }
        }

        /// <summary>A white square with rounded, smoothed corners, made here, which the shapes tint.</summary>
        /// <param name="created">Gets what was made, for its owner to destroy.</param>
        public static Sprite RoundedSprite(int size, float radius, List<Object> created)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Rounded Shape",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            radius = Mathf.Min(radius, size * 0.5f);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // The distance outside the rounded square, from the pixel's middle.
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - radius));
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - radius));
                    float coverage = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(coverage * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            created.Add(texture);
            float border = Mathf.Min(radius, size * 0.5f - 1f);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.hideFlags = HideFlags.DontSave;
            created.Add(sprite);
            return sprite;
        }
    }
}
