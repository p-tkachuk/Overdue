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
    /// The bars of health, NRG and shields, which are nearly the same wherever they are shown. A member without a
    /// shield cell has neither NRG nor shields, and there are cells that give NRG alone.
    /// </summary>
    internal sealed class MemberBars
    {
        /// <summary>The value, and the most, of what a member cannot have.</summary>
        public const float NONE = -1f;

        /// <summary>What stands in place of the figures then.</summary>
        public const string NO_FIGURES = "--";

        /// <summary>The number of the dialogs that is above 0 as soon as the player knows about MysTech.</summary>
        public const string KNOWS_MYSTECH = "mystech_active";

        private readonly IPanels panels;
        private readonly IGameTexts texts;

        public MemberBars(IPanels panels, IGameTexts texts)
        {
            this.panels = panels;
            this.texts = texts;
        }

        public static bool CanHaveShields(Member member) => member.MostShields > 0;

        /// <summary>The bar with health, whole.</summary>
        public FigureBar Health(Member member, BarFigures figures) => new FigureBar
        {
            Title = texts.Text("Health"),
            TitleColor = SheetColors.GREY,
            Value = member.Health,
            Before = member.Health,
            Most = member.MostHealth,
            Mark = member.Health,
            Colors = BarColors.ByShare,
            Figures = figures,
        };

        /// <summary>The bar with NRG and its mark. It has no title yet, and no figures.</summary>
        public FigureBar Nrg(Member member)
        {
            float nrg = NrgOf(member);
            return new FigureBar
            {
                Value = nrg,
                Before = nrg,
                Most = HasCell(member) ? member.MostNrg : NONE,
                Mark = nrg,
                Shade = !HasCell(member) || IsShort(member) ? SheetColors.RED : SheetColors.GREEN,
            };
        }

        /// <summary>Gives a bar with NRG its title.</summary>
        public FigureBar WithTitle(FigureBar nrg)
        {
            nrg.Title = texts.Text("Nrg");
            nrg.TitleColor = SheetColors.GREY;
            return nrg;
        }

        /// <summary>Adds the two that lie over a bar with NRG: what is held of it, and the shields.</summary>
        public void PaintOverNrg(List<Cutout> to, Vector2 from, FigureBar nrg, Story story, Member member)
        {
            if (story.Variables.Number(KNOWS_MYSTECH) > 0.0 && member.NrgAtOnce > 0)
            {
                panels.Bar(to, from, new FigureBar
                {
                    Value = nrg.Value,
                    Before = Math.Max(0f, nrg.Value - member.NrgAtOnce),
                    Most = nrg.Most,
                    Shade = nrg.Shade,
                    IsFromBefore = true,
                    HasLines = true,
                    HasFrame = false,
                });
            }

            PaintShieldsOver(to, from, nrg, member);
        }

        /// <summary>
        /// Adds the shields over a bar with NRG, if the member can have any. When the NRG does not pay for those that
        /// are up, only the mark of the most is there.
        /// </summary>
        public void PaintShieldsOver(List<Cutout> to, Vector2 from, FigureBar nrg, Member member)
        {
            if (HasCell(member) && CanHaveShields(member))
            {
                panels.Bar(to, from, new FigureBar
                {
                    Value = member.Shields,
                    Before = member.Shields,
                    Most = nrg.Most,
                    Mark = member.MostShields,
                    Shade = SheetColors.DARK_GREEN,
                    IsFilled = !IsShort(member),
                    HasFrame = false,
                });
            }
        }

        /// <summary>Has a bar show the shields alone, with how many there can be.</summary>
        public void ShowShields(FigureBar bar, Member member)
        {
            bool canHave = CanHaveShields(member);
            bar.Title = texts.Text("Shield");
            bar.TitleColor = SheetColors.GREY;
            bar.Value = canHave ? member.Shields : NONE;
            bar.Before = bar.Value;
            bar.Most = canHave ? member.MostShields : NONE;
            bar.Mark = bar.Value;
            bar.Shade = IsShort(member) ? SheetColors.RED : SheetColors.DARK_GREEN;
            bar.Figures = BarFigures.Both;
            bar.Word = canHave ? null : NO_FIGURES;
        }

        private static bool HasCell(Member member) => member.MostNrg > 0f;

        // Whole, as it is shown.
        private static float NrgOf(Member member) => HasCell(member) ? MathF.Truncate(member.Nrg) : NONE;

        // Whether the NRG does not pay for the shields that are up.
        private static bool IsShort(Member member) => NrgOf(member) < member.Shields;
    }
}
