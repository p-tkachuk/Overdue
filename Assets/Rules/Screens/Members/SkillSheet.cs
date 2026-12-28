using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The box of a member's skills: the one for the world at the left, those for battles at the right.
    /// </summary>
    internal sealed class SkillSheet
    {
        private const int WORLD_MIDDLE = 413, WORLD_TOP = 61, WORLD_GAP = 2;
        private const int NO_BATTLE_MIDDLE = 550, NO_BATTLE_TOP = 90;
        private const float MASTERED = 2f;

        private static readonly Vector2 FROM = new Vector2(355f, 40f), SIZE = new Vector2(275f, 100f);
        private static readonly Vector2 WORLD_FROM = new Vector2(355f, 56f), WORLD_SIZE = new Vector2(117f, 44f);

        // A line rather than a frame.
        private static readonly Vector2 BATTLE_FROM = new Vector2(474f, 56f), BATTLE_SIZE = new Vector2(156f, -1f);

        // In the order of the texts with their names.
        private static readonly IReadOnlyList<string> WORLD_SKILLS = new[]
        {
            "picklock", "yammer", "comptalk", "analyze", "tractor", "throwloonie", "ragemight",
        };

        private readonly ShownMember shown;
        private readonly SkillChart chart;
        private readonly SheetPen pen;
        private readonly IPanels panels;
        private readonly IGameTexts texts;

        public SkillSheet(ShownMember shown, SkillChart chart, SheetPen pen, IPanels panels, IGameTexts texts)
        {
            this.shown = shown;
            this.chart = chart;
            this.pen = pen;
            this.panels = panels;
            this.texts = texts;
        }

        /// <summary>Adds all of it; nothing while nobody is shown.</summary>
        public void Paint(List<Cutout> to)
        {
            Member member = shown.Member;
            if (member == null)
            {
                return;
            }

            pen.Box(to, FROM, SIZE, texts.Text("CharacterSkills"), true);
            panels.Panel(to, WORLD_FROM, WORLD_SIZE, texts.Text("WorldSkillsHeading"), false, true);
            panels.Panel(to, BATTLE_FROM, BATTLE_SIZE, texts.Text("BattleSkillsHeading"), false, true);
            PaintWorldSkill(to, member);
            if (member.Skills.Count > 0)
            {
                chart.Paint(to, member, shown.SecondsKnown);
            }
            else
            {
                pen.WriteAround(
                    to, texts.Text("NoBattleSkills"), NO_BATTLE_MIDDLE, NO_BATTLE_TOP, SheetColors.WHITE);
            }
        }

        // The place of a skill among the names; -1 for one that has none, which counts as no skill.
        private static int NumberOf(WorldSkill skill)
        {
            for (int number = 0; number < WORLD_SKILLS.Count; number++)
            {
                if (string.Equals(skill.Name, WORLD_SKILLS[number], StringComparison.OrdinalIgnoreCase))
                {
                    return number;
                }
            }

            return -1;
        }

        private void PaintWorldSkill(List<Cutout> to, Member member)
        {
            WorldSkill skill = member.WorldSkills.Count > 0 ? member.WorldSkills[0] : null;
            int number = skill == null ? -1 : NumberOf(skill);
            if (number < 0)
            {
                pen.WriteAround(to, texts.Text("NoWorldSkill"), WORLD_MIDDLE, WORLD_TOP, SheetColors.WHITE);
                return;
            }

            string grade = texts.Text(skill.Level == MASTERED ? "MasteredSkill" : "SkilledSkill");
            int below = WORLD_TOP + WORLD_GAP + pen.Height;
            pen.WriteAround(to, texts.Text("WorldSkillName" + number), WORLD_MIDDLE, WORLD_TOP, SheetColors.WHITE);
            pen.WriteAround(to, grade, WORLD_MIDDLE, below, SheetColors.WHITE);
        }
    }
}
