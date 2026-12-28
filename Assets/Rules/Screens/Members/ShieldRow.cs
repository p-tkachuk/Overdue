using Overdue.Files;
using Overdue.Painting;

namespace Overdue.Screens
{
    /// <summary>The row of the figures in which the player sets how many shields are up.</summary>
    internal sealed class ShieldRow
    {
        private readonly ShownMember shown;
        private readonly MemberBars bars;
        private readonly IGameTexts texts;

        public ShieldRow(ShownMember shown, MemberBars bars, IGameTexts texts)
        {
            this.shown = shown;
            this.bars = bars;
            this.texts = texts;
            Slider.Bar.IsTitleAbove = false;
            Slider.Bar.TitleFont = SheetPen.FONT;
        }

        /// <summary>Its bar stands in one line with those of the other rows.</summary>
        public NumberSlider Slider { get; } = new NumberSlider(363, 218)
        {
            Width = 274, Height = 16, TakesDigits = true, IsDim = true,
        };

        /// <summary>
        /// It is as the records and the time say now. The player can set something only for him who is shown, and not
        /// while that one is compared.
        /// </summary>
        public void Update()
        {
            if (shown.Member == null)
            {
                Slider.IsDim = true;
                return;
            }

            bool isCompared = shown.IsCompared, canHave = MemberBars.CanHaveShields(shown.Member);
            Slider.IsDim = isCompared || !canHave;
            Slider.Help = canHave ? texts.Text("ModifyYourShieldSettings") : null;
            bars.ShowShields(Slider.Bar, isCompared ? shown.Other : shown.Member);
            Slider.Bar.Grown = isCompared ? 1f : shown.Grown;
        }
    }
}
