using System;
using System.Linq;
using Overdue.Files;

namespace Overdue.Maps
{
    /// <summary>
    /// How strong the lamps of all maps are. Those with low numbers flicker by a text of the game, a letter for each
    /// step; the others are switched.
    /// </summary>
    internal sealed class LampPatterns
    {
        private const string TEXT = "LightPattern";
        private const char DARK = 'a';

        // How many letters after the dark one the strength is 1.
        private const float LETTERS_TO_FULL = 12f;

        // For each lamp that flickers, its strength at each step; null for one that does not.
        private readonly float[][] strengths = new float[Lights.FIRST_SWITCHED][];

        public LampPatterns(IGameTexts texts)
        {
            for (int lamp = 0; lamp < strengths.Length; lamp++)
            {
                string name = TEXT + lamp;
                string letters = texts.HasText(name) ? texts.Text(name) : string.Empty;
                if (letters.Length > 0)
                {
                    strengths[lamp] = letters.Select(letter => Math.Max(letter - DARK, 0) / LETTERS_TO_FULL).ToArray();
                }
            }
        }

        /// <summary>How strong a lamp is now: 0 for dark, 1 for full, and up to a bit more than 2.</summary>
        public float Strength(int lamp, Lights lights)
        {
            if (lamp >= Lights.FIRST_SWITCHED)
            {
                return lights.Out.Contains(lamp) ? 0 : 1;
            }

            float[] steps = strengths[lamp];
            if (steps == null)
            {
                return 1;
            }

            // Also for a step before the first.
            long step = lights.Step % steps.Length;
            return steps[step < 0 ? step + steps.Length : step];
        }
    }
}
