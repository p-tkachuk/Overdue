using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Screens
{
    /// <summary>The rows of the figures that have a word for how good they are, from the uppermost down.</summary>
    internal enum FigureRow
    {
        Might,
        Agility,
        Wisdom,

        /// <summary>From here on it goes by gear, so it can be compared, and the player has to learn of it.</summary>
        Beefiness,
        Beat,
        Speed,
        BeatBlock,
        MysBeat,
        MysBlock,

        /// <summary>From here on it is about one thing that is worn, or is not.</summary>
        Weapon,
        MysPower,
        MysAffinity,
    }

    /// <summary>Where a row is, and what is written before it.</summary>
    internal readonly struct FigureRowLook
    {
        public FigureRowLook(FigureRow row, int top, string title, in Vector4 color, string knownBy)
        {
            Row = row;
            Top = top;
            Title = title;
            Color = color;
            KnownBy = knownBy;
        }

        public FigureRow Row { get; }

        public int Top { get; }

        /// <summary>The name of its text.</summary>
        public string Title { get; }

        public Vector4 Color { get; }

        /// <summary>
        /// The number of the dialogs that is above 0 as soon as the player knows it; null when he always does.
        /// </summary>
        public string KnownBy { get; }
    }

    /// <summary>The table of these rows.</summary>
    internal static class FigureRows
    {
        private const string KNOWS_BATTLES = "whack_has_taught_you_well", KNOWS_MYSTECH = MemberBars.KNOWS_MYSTECH;

        private static readonly Vector4 RED = SheetColors.Of(255f, 0f, 0f), BLUE = SheetColors.Of(128f, 128f, 255f);

        public static readonly IReadOnlyList<FigureRowLook> ALL = new[]
        {
            new FigureRowLook(FigureRow.Might, 241, "Might", RED, null),
            new FigureRowLook(FigureRow.Agility, 257, "Agility", BLUE, null),
            new FigureRowLook(FigureRow.Wisdom, 273, "Wisdom", SheetColors.Of(0f, 255f, 0f), null),
            new FigureRowLook(FigureRow.Beefiness, 294, "Beefiness", RED, KNOWS_BATTLES),
            new FigureRowLook(FigureRow.Beat, 310, "Beat", SheetColors.Of(255f, 0f, 255f), KNOWS_BATTLES),
            new FigureRowLook(FigureRow.Speed, 326, "Speed", BLUE, KNOWS_BATTLES),
            new FigureRowLook(FigureRow.BeatBlock, 342, "BeatBlock", SheetColors.Of(0f, 192f, 192f), KNOWS_BATTLES),
            new FigureRowLook(FigureRow.MysBeat, 358, "MysBeat", SheetColors.Of(0f, 128f, 0f), KNOWS_MYSTECH),
            new FigureRowLook(FigureRow.MysBlock, 374, "MysBlock", SheetColors.Of(255f, 255f, 0f), KNOWS_MYSTECH),
            new FigureRowLook(FigureRow.Weapon, 395, "Weapon", SheetColors.GREY, KNOWS_BATTLES),
            new FigureRowLook(FigureRow.MysPower, 416, "MysPower", SheetColors.GREY, KNOWS_MYSTECH),
            new FigureRowLook(FigureRow.MysAffinity, 432, "MysAffinity", SheetColors.GREY, KNOWS_MYSTECH),
        };
    }
}
