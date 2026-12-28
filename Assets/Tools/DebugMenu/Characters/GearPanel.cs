using System;
using System.Collections.Generic;
using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>The five places where a character wears something. A click on one opens the list for it.</summary>
    internal sealed class GearPanel
    {
        public const float HEIGHT = ROWS_TOP + GearChanges.PLACES * STEP + 6f;

        private const float ROWS_TOP = 36f;
        private const float STEP = 58f;
        private const float ROW_HEIGHT = STEP - 6f;
        private const float PAD = DebugPage.PAD;
        private const float NAME_TOP = 5f;
        private const float NAME_HEIGHT = 23f;

        private readonly DebugDesk desk;
        private readonly List<Row> rows = new List<Row>();
        private Member member;

        /// <param name="picked">Takes the place that was clicked.</param>
        public GearPanel(
            DebugDesk desk, DebugKit kit, Transform parent, float left, float top, float width, Action<int> picked)
        {
            this.desk = desk;
            RectTransform panel = kit.Panel(parent, left, top, width, HEIGHT, PANEL);
            kit.Heading(panel, "GEAR", PAD, 10f, 200f);
            for (int index = 0; index < GearChanges.PLACES; index++)
            {
                int place = index;
                rows.Add(new Row(
                    kit, panel, ROWS_TOP + index * STEP, width - 2f * PAD, () => picked(place), () => TakeOff(place)));
            }
        }

        /// <param name="openAt">The place that the list is open for; null for none.</param>
        public void Show(Member shown, int? openAt)
        {
            member = shown;
            Thing[] worn = desk.Play.Gear.Worn(member);
            for (int place = 0; place < rows.Count; place++)
            {
                rows[place].Show(desk.Play, place, worn[place], place == openAt);
            }
        }

        private void TakeOff(int place)
        {
            string name = desk.Play.Things.ShownName(desk.Play.Gear.Worn(member)[place]);
            desk.Do(desk.Play.Gear.TakeOff(member, place), $"{member.Name} takes off the {name}.");
        }

        private sealed class Row
        {
            private readonly DebugButton button;
            private readonly Text slot;
            private readonly Text name;
            private readonly Text detail;
            private readonly DebugButton off;

            public Row(DebugKit kit, Transform parent, float top, float width, Action clicked, Action takeOff)
            {
                button = kit.Button(
                    parent, string.Empty, PAD, top, width, "Click to choose what goes here, out of all that fits.",
                    clicked, ROW_HEIGHT);
                Transform inside = button.Rect;
                slot = kit.Label(inside, string.Empty, 14, TEXT_MUTED, 12f, 0f, 104f, ROW_HEIGHT);
                name = kit.Label(
                    inside, string.Empty, 16, TEXT, 118f, NAME_TOP, width - 170f, NAME_HEIGHT, FontStyle.Bold);
                detail = kit.Label(inside, string.Empty, 13, TEXT_MUTED, 118f, 27f, width - 170f, 19f);
                off = kit.Button(
                    inside, "×", width - 42f, 11f, 30f, "Takes it off, back to what is carried.", takeOff, 30f);
            }

            public void Show(PlayedStory play, int place, Thing worn, bool isOpen)
            {
                slot.text = play.Gear.NameOf(place);
                DebugKit.Fit(name, worn == null ? "Nothing" : play.Things.ShownName(worn));
                DebugKit.Fit(detail, worn == null ? string.Empty : play.Describe(worn));
                name.color = worn == null ? TEXT_FAINT : TEXT;

                // Alone, it is in the middle of the row.
                RectTransform rect = name.rectTransform;
                rect.anchoredPosition = new Vector2(
                    rect.anchoredPosition.x, worn == null ? (NAME_HEIGHT - ROW_HEIGHT) / 2f : -NAME_TOP);
                button.IsEnabled = !play.IsInBattle;
                button.IsChosen = isOpen;
                off.IsShown = worn != null && !play.IsInBattle;
            }
        }
    }
}
