using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tools.StartMenu
{
    /// <summary>
    /// The page with a switch for each of the game's own faults that we mend, in groups side by side, and one above
    /// them that turns all of them at once.
    /// </summary>
    internal sealed class FixesPage
    {
        private const float ALL_TOP = 170f;
        private const float GROUPS_TOP = ALL_TOP + SwitchRow.HEIGHT + 30f;
        private const float BELOW_HEADING = 30f;
        private const float ROW_STEP = SwitchRow.HEIGHT + 8f;
        private const float ABOVE_FOOT = 18f;
        private const float GAP = 28f;
        private const float BACK_WIDTH = 230f;

        private readonly StartSwitch[] fixes;
        private readonly SwitchRow[] rows;
        private readonly SwitchRow all;
        private readonly Action keep;

        /// <param name="keep">Asked after each change.</param>
        /// <param name="back">Goes back to the page before.</param>
        public FixesPage(Transform canvas, IReadOnlyList<SwitchGroup> groups, Action keep, Action back)
        {
            this.keep = keep;
            fixes = groups.SelectMany(group => group.Switches).ToArray();
            int mostRows = groups.Max(group => group.Switches.Length);
            float footTop = GROUPS_TOP + BELOW_HEADING + mostRows * ROW_STEP + ABOVE_FOOT;
            Page = new StartPage(
                canvas, "FIXES", "Repairs of the game's own faults. Leave them off to keep it as it was.", footTop);
            all = Page.AddSwitch(
                StartPage.PAD, ALL_TOP, StartPage.WIDTH,
                new StartSwitch(
                    "Enable all", "Turns on every fix below. When all of them are on, it turns them off.",
                    () => On == Count, _ => { }),
                TurnAll);

            float width = (StartPage.WIDTH - (groups.Count - 1) * GAP) / groups.Count;
            var columns = new List<SwitchRow[]>();
            for (int column = 0; column < groups.Count; column++)
            {
                columns.Add(AddGroup(groups[column], StartPage.PAD + column * (width + GAP), width));
            }

            rows = columns.SelectMany(column => column).ToArray();
            Page.Add(Page.Controls.Secondary(
                "Back", StartPage.RIGHT - BACK_WIDTH, footTop + StartPage.BUTTONS_DOWN, BACK_WIDTH,
                StartPage.BUTTON_HEIGHT, "Back to the start. Escape does the same.", back));
            Page.Link(columns.Select(column => column.Select(row => (Selectable)row.Toggle).ToArray()).ToArray());
        }

        public StartPage Page { get; }

        /// <summary>The control that has the keys when the page comes up.</summary>
        public Selectable First => all.Toggle;

        /// <summary>How many fixes are on.</summary>
        public int On => fixes.Count(fix => fix.IsOn());

        /// <summary>How many fixes there are.</summary>
        public int Count => fixes.Length;

        private SwitchRow[] AddGroup(SwitchGroup group, float left, float width)
        {
            Page.Controls.Heading(group.Heading, left, GROUPS_TOP);
            return group.Switches.Select((fix, row) => Page.AddSwitch(
                left, GROUPS_TOP + BELOW_HEADING + row * ROW_STEP, width, fix, isOn => Turn(fix, isOn))).ToArray();
        }

        private void Turn(StartSwitch fix, bool isOn)
        {
            fix.Set(isOn);
            keep();
            all.Toggle.SetIsOnWithoutNotify(On == Count);
        }

        private void TurnAll(bool isOn)
        {
            for (int index = 0; index < fixes.Length; index++)
            {
                fixes[index].Set(isOn);
                rows[index].Toggle.SetIsOnWithoutNotify(isOn);
            }

            keep();
        }
    }
}
