using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>The battle skills of a character, each known or not, and the skills for the world.</summary>
    internal sealed class SkillsPanel
    {
        private const float PAD = DebugPage.PAD;
        private const float ROWS_TOP = 36f;
        private const float STEP = 40f;

        // As many as each character of the game has.
        private const int ROWS = 4;
        private const float BATTLE_HEIGHT = ROWS_TOP + ROWS * STEP + 6f;

        private const int WORLD_COLUMNS = 2;
        private const float WORLD_STEP = 32f;

        // The words for the levels of a skill for the world.
        private static readonly string[] LEVELS = { "no", "learned", "mastered" };

        private readonly DebugDesk desk;
        private readonly List<(GameObject Row, Text Name, Text Cost, DebugSwitch Known)> rows =
            new List<(GameObject, Text, Text, DebugSwitch)>();
        private readonly List<DebugButton> world = new List<DebugButton>();
        private readonly DebugButton learnAll;
        private IReadOnlyList<GameRecord> skills = Array.Empty<GameRecord>();
        private Member member;

        public SkillsPanel(DebugDesk desk, DebugKit kit, Transform parent, float left, float top, float width)
        {
            this.desk = desk;
            RectTransform panel = kit.Panel(parent, left, top, width, BATTLE_HEIGHT, PANEL);
            kit.Heading(panel, "BATTLE SKILLS", PAD, 10f, 200f);
            learnAll = kit.Button(
                panel, "Learn all", width - PAD - 92f, 6f, 90f, "Teaches every battle skill.", LearnAll, 26f, 14);
            for (int index = 0; index < ROWS; index++)
            {
                AddRow(kit, panel, index, width - 2f * PAD);
            }

            top += BATTLE_HEIGHT + 12f;
            panel = kit.Panel(parent, left, top, width, DebugPage.HEIGHT - top, PANEL);
            kit.Heading(panel, "WORLD SKILLS", PAD, 8f, 200f);
            float each = (width - 2f * PAD - 8f) / WORLD_COLUMNS;
            for (int index = 0; index < SkillChanges.WorldCount; index++)
            {
                int number = index;
                world.Add(kit.Button(
                    panel, string.Empty, PAD + index % WORLD_COLUMNS * (each + 8f),
                    30f + index / WORLD_COLUMNS * WORLD_STEP, each,
                    "Click to go from no skill to learned, to mastered, and back.", () => TurnWorldSkill(number), 28f,
                    14));
            }
        }

        public void Show(Member shown)
        {
            member = shown;
            bool isFixed = desk.Play.IsInBattle;
            skills = desk.Play.Skills.Of(member.Name);
            for (int index = 0; index < rows.Count; index++)
            {
                (GameObject row, Text name, Text cost, DebugSwitch known) = rows[index];
                bool isShown = index < skills.Count;
                row.SetActive(isShown);
                if (isShown)
                {
                    name.text = desk.Play.Goods.ShownName(skills[index]);
                    cost.text = $"{SkillChanges.CostOf(skills[index])} bouge";
                    known.Show(SkillChanges.Knows(member, skills[index]), !isFixed);
                }
            }

            learnAll.IsEnabled = !isFixed && skills.Any(skill => !SkillChanges.Knows(member, skill));
            for (int number = 0; number < world.Count; number++)
            {
                int level = SkillChanges.WorldLevelOf(member, number);
                string name = desk.Play.Skills.WorldNameOf(number);
                world[number].Label = level == 0 ? name : $"{name}: {LEVELS[Math.Min(level, LEVELS.Length - 1)]}";
                world[number].IsChosen = level > 0;
            }
        }

        private void AddRow(DebugKit kit, Transform panel, int index, float width)
        {
            RectTransform row = UiKit.CreateRect("Skill", panel);
            Place(row, PAD, ROWS_TOP + index * STEP, width, STEP);
            Text name = kit.Label(row, string.Empty, 16, TEXT, 2f, 0f, 260f, STEP);
            Text cost = kit.Label(row, string.Empty, 14, TEXT_MUTED, 262f, 0f, 120f, STEP);
            DebugSwitch known = kit.Switch(
                row, width - DebugSwitch.WIDTH, (STEP - DebugSwitch.HEIGHT) / 2f, "Known or not.",
                isKnown => Turn(skills[index], isKnown));
            rows.Add((row.gameObject, name, cost, known));
        }

        private void Turn(GameRecord skill, bool isKnown) => desk.Do(
            desk.Play.Skills.Set(member, skill, isKnown),
            $"{member.Name} {(isKnown ? "knows" : "has forgotten")} {desk.Play.Goods.ShownName(skill)}.");

        private void LearnAll()
        {
            string problem = null;
            foreach (GameRecord skill in skills)
            {
                problem ??= desk.Play.Skills.Set(member, skill, true);
            }

            desk.Do(problem, $"{member.Name} knows every battle skill.");
        }

        private void TurnWorldSkill(int number)
        {
            int next = (SkillChanges.WorldLevelOf(member, number) + 1) % LEVELS.Length;
            SkillChanges.SetWorldLevel(member, number, next);
            desk.Do(null, $"{member.Name}, {desk.Play.Skills.WorldNameOf(number)}: {LEVELS[next]}.");
        }
    }
}
