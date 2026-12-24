using System;
using System.Collections.Generic;

namespace Overdue.Maps
{
    /// <summary>
    /// What a body of fog writes under "message": a digit for where it is strongest, a digit for how much it pulses,
    /// and a number for how slowly.
    /// </summary>
    internal readonly struct FogMessage
    {
        private const int SHORTEST = 3;
        private const string WITHOUT = "000";
        private const int PULSE_START = 2;

        private const float HUNDREDTHS = 100f;
        private const int TENS = 10;

        // More would not fit a list; it would go on for years.
        private const float SLOWEST = 1e9f;

        public FogMessage(string text)
        {
            string message = text.Length < SHORTEST ? WITHOUT : text;
            StrongestAt = message[0];
            var tens = (int)(Math.Min(Words.ToNumber(message.Substring(PULSE_START)), SLOWEST) / TENS);
            Pulse = tens < 1
                ? Array.Empty<float>()
                : (IReadOnlyList<float>)new FogPulse(2 * tens - 1, DigitOf(message[1]) / HUNDREDTHS);
        }

        /// <summary>The digit that says at which end of the body the fog is strongest.</summary>
        public char StrongestAt { get; }

        /// <summary>As in <see cref="FogBody.Pulse"/>.</summary>
        public IReadOnlyList<float> Pulse { get; }

        private static int DigitOf(char letter) => letter >= '0' && letter <= '9' ? letter - '0' : 0;
    }
}
