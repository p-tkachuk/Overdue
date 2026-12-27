using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>
    /// Shows how much there is of something: of a setting, of somebody's health. It is 90 wide and 12 high. Made and
    /// changed by who shows it, painted by <see cref="IPanels.Bar"/>.
    /// </summary>
    public sealed class FigureBar
    {
        /// <summary>The name of what it shows; null for nothing. An empty one counts as a title.</summary>
        public string Title { get; set; }

        public string TitleFont { get; set; } = "_anox10";

        /// <summary>What the colours of the title's font are multiplied by.</summary>
        public Vector4 TitleColor { get; set; } = Vector4.One;

        /// <summary>Whether the title is over the bar. Else it ends before the left end.</summary>
        public bool IsTitleAbove { get; set; }

        public float Value { get; set; }

        /// <summary>The value of a full bar.</summary>
        public float Most { get; set; }

        /// <summary>
        /// An earlier value: what has been lost since is painted grey. Whoever has none to show sets it to
        /// <see cref="Value"/>.
        /// </summary>
        public float Before { get; set; }

        /// <summary>A value that a thin line shows; 0 for no line.</summary>
        public float Mark { get; set; }

        public BarColors Colors { get; set; }

        /// <summary>Its colours when <see cref="Colors"/> says so.</summary>
        public BarShade Shade { get; set; } = BarShade.USUAL;

        /// <summary>
        /// For <see cref="BarColors.ByValue"/>: a word for each of its six colours, from the worst to the best. The one
        /// that fits stands in place of <see cref="Word"/>. Null for none.
        /// </summary>
        public IReadOnlyList<string> Grades { get; set; }

        public BarFigures Figures { get; set; }

        /// <summary>A text that is written where the figures would be; with null they are there.</summary>
        public string Word { get; set; }

        /// <summary>
        /// Whether arrows up or down stand in place of the figures when <see cref="Value"/> is not
        /// <see cref="Before"/>.
        /// </summary>
        public bool HasArrows { get; set; }

        /// <summary>Whether it has a frame and an empty bar behind it.</summary>
        public bool HasFrame { get; set; } = true;

        /// <summary>Whether its frame is the bright one.</summary>
        public bool IsLit { get; set; }

        /// <summary>Whether it is filled. Else it has the mark alone.</summary>
        public bool IsFilled { get; set; } = true;

        /// <summary>Whether it is filled from <see cref="Before"/> to the value, and not from its left end.</summary>
        public bool IsFromBefore { get; set; }

        /// <summary>
        /// Whether dark lines run through what is filled: that part of it is there, but something holds it.
        /// </summary>
        public bool HasLines { get; set; }

        /// <summary>
        /// The player does not know it yet: noise and question marks stand for the bar, its title and its figures.
        /// </summary>
        public bool IsUnknown { get; set; }

        /// <summary>
        /// How much of the second has gone by in which it fills up after it was shown first, from 0 to 1. Whoever shows
        /// it moves it on.
        /// </summary>
        public float Grown { get; set; } = 1f;
    }

    /// <summary>By what a bar has its colours.</summary>
    public enum BarColors
    {
        /// <summary>By <see cref="FigureBar.Shade"/>.</summary>
        Own,

        /// <summary>By how full it is: from red to green.</summary>
        ByShare,

        /// <summary>By its value, in six steps from red to green.</summary>
        ByValue,
    }

    /// <summary>Which figures a bar has.</summary>
    public enum BarFigures
    {
        None,

        /// <summary>The value and the most, beside it.</summary>
        Both,

        /// <summary>How much is missing to the most, beside it.</summary>
        Missing,

        /// <summary>The value, in it.</summary>
        Inside,
    }

    /// <summary>The three colours of a filled bar, from its rim to its middle.</summary>
    public readonly struct BarShade
    {
        /// <summary>Yellow.</summary>
        public static readonly BarShade USUAL = new BarShade(
            new Vector4(52f, 48f, 0f, 255f) / 255f, new Vector4(176f, 160f, 0f, 255f) / 255f,
            new Vector4(1f, 1f, 0f, 1f));

        public BarShade(in Vector4 rim, in Vector4 between, in Vector4 middle)
        {
            Rim = rim;
            Between = between;
            Middle = middle;
        }

        public Vector4 Rim { get; }

        public Vector4 Between { get; }

        public Vector4 Middle { get; }
    }
}
