using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Cutscenes
{
    [Flags]
    internal enum BeamFlags
    {
        Shrinks = 0x1,
        Fades = 0x2,
        Glows = 0x20,
        Grows = 0x40,
        IsLightning = 0x200,
        IsClearAtTarget = 0x800,
        IsClearAtSource = 0x1000,

        /// <summary>It does not grow older.</summary>
        IsEndless = 0x2000,
    }

    /// <summary>How a beam looks and how long it lasts, as a script or a dialog writes it.</summary>
    internal sealed class BeamLook
    {
        /// <summary>How many words there are from the first colour to the flags.</summary>
        public const int WORDS = 14;

        // Where each word is, counted from the first colour's red.
        private const int COLOR = 0;
        private const int ALPHA = 3;
        private const int SECOND_COLOR = 4;
        private const int DURATION = 7;
        private const int RADIUS = 8;
        private const int SECOND_RADIUS = 9;
        private const int PICTURE = 10;
        private const int SPEED_ALONG = 11;
        private const int SPEED_ACROSS = 12;
        private const int FLAGS = 13;
        private const int POINTS = 14;

        private const double MILLISECONDS_PER_SECOND = 1000;

        private readonly BeamFlags flags;

        /// <param name="words">The words from the first colour to the flags, and the count of points if there is
        /// one.</param>
        public BeamLook(IReadOnlyList<string> words)
        {
            Color = ColorAt(words, COLOR);
            Alpha = UpToOne(words[ALPHA]);
            SecondColor = ColorAt(words, SECOND_COLOR);
            Seconds = (float)(NumberText.Real(words[DURATION]) / MILLISECONDS_PER_SECOND);
            Radius = FromZero(words[RADIUS]);
            SecondRadius = FromZero(words[SECOND_RADIUS]);
            Picture = FromZero(words[PICTURE]);
            flags = (BeamFlags)(int)NumberText.Code(words[FLAGS]);
            Speed = new Vector2(FromZero(words[SPEED_ALONG]), FromZero(words[SPEED_ACROSS]));
            Points = words.Count > POINTS ? FromZero(words[POINTS]) : 0;
        }

        /// <summary>The colour at the beginning of the beam's time.</summary>
        public Vector3 Color { get; }

        /// <summary>The colour at the end of the beam's time.</summary>
        public Vector3 SecondColor { get; }

        public float Alpha { get; }

        /// <summary>How long the beam lasts.</summary>
        public float Seconds { get; }

        public int Radius { get; }

        /// <summary>
        /// The radius at a straight beam's target end. Lightning's points stray by up to one less.
        /// </summary>
        public int SecondRadius { get; }

        /// <summary>The number of the picture; 0 for none.</summary>
        public int Picture { get; }

        /// <summary>How many pictures a second the picture slides along the beam and across it.</summary>
        public Vector2 Speed { get; }

        /// <summary>The count of lightning's points as written; 0 when it is left out.</summary>
        public int Points { get; }

        public bool Has(BeamFlags flag) => (flags & flag) != 0;

        private static Vector3 ColorAt(IReadOnlyList<string> words, int index) => new Vector3(
            UpToOne(words[index]), UpToOne(words[index + 1]), UpToOne(words[index + 2]));

        /// <summary>A share of a colour or an alpha; above 1 counts as 1.</summary>
        private static float UpToOne(string word) => (float)Math.Min(1, NumberText.Real(word));

        /// <summary>A whole number that is not below 0.</summary>
        private static int FromZero(string word) => Math.Max(0, NumberText.Whole(word));
    }
}
