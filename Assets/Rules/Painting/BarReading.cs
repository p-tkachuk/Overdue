using System;

namespace Overdue.Painting
{
    /// <summary>What a bar of figures shows at this moment. While it still grows that is less than its value.</summary>
    internal readonly struct BarReading
    {
        /// <summary>The number of the best grade. The worst is 0.</summary>
        public const int BEST_GRADE = 5;

        // By how much the value of each grade can be higher than that of the one before.
        private const float GRADE_STEP = 15f;

        private readonly FigureBar bar;

        public BarReading(FigureBar bar)
        {
            this.bar = bar;
            Value = bar.Grown < 1f ? Math.Min(bar.Value, bar.Grown * bar.Grown * bar.Most) : bar.Value;
        }

        public float Value { get; }

        /// <summary>Whether the bar has room for anything. If not, nothing can be a share of it.</summary>
        public bool HasRoom => bar.Most > 0f;

        /// <summary>How much of the most the value is. Only for a bar that has room.</summary>
        public float Share => Value / bar.Most;

        /// <summary>How good the value is by itself, whatever the most is.</summary>
        public int Grade
        {
            get
            {
                int grade = 0;
                while (grade < BEST_GRADE && Value > (grade + 1) * GRADE_STEP)
                {
                    grade++;
                }

                return grade;
            }
        }

        public BarShade Shade
        {
            get
            {
                if (!HasRoom || bar.Colors == BarColors.Own)
                {
                    return bar.Shade;
                }

                return bar.Colors == BarColors.ByShare ? BarShades.ByShare(Share) : BarShades.ByGrade(Grade);
            }
        }

        /// <summary>How many pixels a number goes along the bar.</summary>
        public int LengthOf(float number) => HasRoom
            ? (int)Math.Clamp(number / bar.Most * BarBands.WIDTH + 0.5f, 0f, BarBands.WIDTH) : 0;
    }
}
