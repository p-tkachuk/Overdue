using System;
using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>Where the bar of a slider lies, and which number belongs to a pixel on it.</summary>
    internal static class SliderPlace
    {
        // So many pixels beside its ends still count as the bar.
        private const int BESIDE = 13;

        /// <summary>The left side of the bar.</summary>
        public static int BarLeft(this NumberSlider slider) => slider.X + (slider.Width - BarBands.WIDTH) / 2;

        public static int BarTop(this NumberSlider slider) => slider.Y + (slider.Height - BarBands.HEIGHT) / 2;

        /// <summary>The most, which is a whole number for a slider.</summary>
        public static int Most(this NumberSlider slider) => (int)slider.Bar.Most;

        public static bool IsOnBar(this NumberSlider slider, Vector2 pixel)
        {
            float along = pixel.X - slider.BarLeft();
            float down = pixel.Y - slider.BarTop();
            return along >= -BESIDE && along <= BarBands.WIDTH + BESIDE && down >= 0f && down <= BarBands.HEIGHT;
        }

        /// <summary>The number that belongs to a pixel. Beside the bar it is that of the nearer end.</summary>
        public static int NumberAt(this NumberSlider slider, Vector2 pixel)
        {
            int along = Math.Clamp((int)pixel.X - slider.BarLeft(), 0, BarBands.WIDTH);
            return (int)((long)slider.Most() * along / BarBands.WIDTH);
        }
    }
}
