using System;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>The figures of a character, each with its slider, and what they come to with the gear.</summary>
    internal sealed class FiguresPanel
    {
        public const float WIDTH = 690f;

        private const float ROWS_TOP = 34f;
        private const float ROWS = 8f;
        private const float PAD = DebugPage.PAD;

        // As far as the slider goes. More can be typed.
        private const int USUAL_BONUS = 100;

        private static readonly string[] TOTALS =
        {
            "Beefiness", "Beat", "Block", "Speed", "Mystic beat", "Mystic block",
        };

        private readonly DebugDesk desk;
        private readonly NumberRow level;
        private readonly NumberRow experience;
        private readonly NumberRow health;
        private readonly NumberRow nrg;
        private readonly NumberRow shields;
        private readonly NumberRow bouge;
        private readonly NumberRow body;
        private readonly NumberRow mind;
        private readonly Text[] totals;
        private Member member;

        public FiguresPanel(DebugDesk desk, DebugKit kit, Transform parent, float top)
        {
            this.desk = desk;
            float height = ROWS_TOP + ROWS * NumberRow.HEIGHT + 8f;
            RectTransform panel = kit.Panel(parent, 0f, top, WIDTH, height, PANEL);
            kit.Heading(panel, "FIGURES", PAD, 10f, 300f);
            float next = ROWS_TOP;
            NumberRow Row(string name, string help, int step, Func<long, string> set)
            {
                var row = new NumberRow(
                    kit, panel, PAD, next, WIDTH - 2f * PAD, name, help, step, wanted => desk.Do(set(wanted), null));
                next += NumberRow.HEIGHT;
                return row;
            }

            level = Row(
                "Level", "The level. The experience goes with it.", 1,
                wanted => desk.Play.Figures.SetLevel(member, wanted));
            experience = Row(
                "Experience", "The slider goes as far as the next level. More can be typed.", 100,
                wanted => desk.Play.Figures.SetExperience(member, wanted));
            health = Row(
                "Hit points", "The hit points that are left.", 10,
                wanted => desk.Play.Figures.SetHealth(member, wanted));
            nrg = Row("NRG", "The NRG that is left.", 10, wanted => desk.Play.Figures.SetNrg(member, wanted));
            shields = Row(
                "Shields", "How many shields are up.", 1, wanted => desk.Play.Figures.SetShields(member, wanted));
            bouge = Row("Bouge", "The bouge that is there now.", 1, wanted => desk.Play.Figures.SetBouge(member, wanted));
            body = Row(
                "Body bonus", "A bonus to the figures of the body. A save keeps it.", 1,
                wanted => desk.Play.Figures.SetBodyBonus(member, wanted));
            mind = Row(
                "Mind bonus", "A bonus to the mystic figures. A save keeps it.", 1,
                wanted => desk.Play.Figures.SetMindBonus(member, wanted));
            totals = BuildTotals(kit, parent, top + height + 12f);
        }

        public void Show(Member shown)
        {
            member = shown;
            FigureChanges figures = desk.Play.Figures;
            if (desk.Play.IsInBattle)
            {
                level.Refuse($"{member.Level}. {PlayedStory.NOT_IN_A_BATTLE}");
                experience.Refuse($"{NumberRow.Written(member.Experience)}. {PlayedStory.NOT_IN_A_BATTLE}");
                shields.Refuse(PlayedStory.NOT_IN_A_BATTLE);
            }
            else
            {
                level.Show(member.Level, figures.FirstLevel, figures.LastLevel, $"of {figures.LastLevel}");
                ShowExperience(figures);
                ShowPart(shields, member.Shields, member.MostShields, 0);
            }

            ShowPart(health, member.Health, member.MostHealth, desk.Play.IsInBattle ? 0 : 1);
            ShowPart(nrg, member.Nrg, member.MostNrg, 0);
            if (figures.WhyNoBouge(member) is string reason)
            {
                bouge.Refuse(reason);
            }
            else
            {
                ShowPart(bouge, member.Bouge, member.MostBouge, 0);
            }

            body.Show(member.BodyBonus, 0, Math.Max(USUAL_BONUS, member.BodyBonus), $"up to {FigureChanges.MOST_BONUS}");
            mind.Show(member.MindBonus, 0, Math.Max(USUAL_BONUS, member.MindBonus), $"up to {FigureChanges.MOST_BONUS}");
            ShowTotals(figures.Totals(member));
        }

        private void ShowExperience(FigureChanges figures)
        {
            IMembers members = desk.Play.Members;
            int begin = members.ExperienceAt(member.Level);
            if (member.Level >= figures.LastLevel)
            {
                experience.Show(member.Experience, begin, member.Experience, "the last level");
                return;
            }

            int next = members.ExperienceAt(member.Level + 1);
            experience.Show(
                member.Experience, begin, next - 1, $"{NumberRow.Written((long)next - member.Experience)} to go");
        }

        // A number that is a part of the most there can be.
        private static void ShowPart(NumberRow row, float now, float most, int least)
        {
            if (most < 1f)
            {
                row.Refuse("Nothing that this character wears gives any.");
            }
            else
            {
                row.Show((long)now, least, (long)most, $"of {NumberRow.Written((long)most)}");
            }
        }

        private void ShowTotals(BattleFigures now)
        {
            int[] numbers = { now.Beefiness, now.Beat, now.Block, now.Speed, now.MysticBeat, now.MysticBlock };
            for (int index = 0; index < numbers.Length; index++)
            {
                totals[index].text = numbers[index].ToString();
            }
        }

        private static Text[] BuildTotals(DebugKit kit, Transform parent, float top)
        {
            RectTransform panel = kit.Panel(parent, 0f, top, WIDTH, 104f, PANEL);
            kit.Heading(panel, "TOTALS, WITH THE GEAR", PAD, 10f, 400f);
            float width = (WIDTH - 2f * PAD) / TOTALS.Length;
            return TOTALS.Select((name, index) =>
            {
                float left = PAD + index * width;
                kit.Label(panel, name, 13, TEXT_MUTED, left, 70f, width, 20f);
                return kit.Label(panel, string.Empty, 24, TEXT, left, 38f, width, 32f, FontStyle.Bold);
            }).ToArray();
        }
    }
}
