using System;
using Overdue.Settings;

namespace Overdue.Menus
{
    /// <summary>
    /// The settings that the options show and change, by their names without what they begin with. Each number is there
    /// twice: as the player wants it, and as the program goes by it now.
    /// </summary>
    internal sealed class OptionNumbers
    {
        /// <summary>The setting for more than plain pictures.</summary>
        public const string FANCY = "usefancy2dgraphics";

        private const string WANTED = "u_";

        private const float ALL = 100f;

        // Settings are kept with six digits. What is lost by that must not take a step off.
        private const float LOST = 0.01f;

        private readonly ISettings settings;

        public OptionNumbers(ISettings settings) => this.settings = settings;

        /// <summary>Whose settings they are.</summary>
        public string User => settings.User;

        /// <summary>Whether the player wants more than plain pictures.</summary>
        public bool IsFancy => Wanted(FANCY) != 0f;

        public float Wanted(string name) => settings.Number(WANTED + name);

        public float InUse(string name) => settings.Number(name);

        /// <summary>Whether the player wants another number than the one in use.</summary>
        public bool IsWaiting(string name) => Wanted(name) != InUse(name);

        /// <summary>The number that the setting has at first.</summary>
        public float Start(string name) => settings.Start(WANTED + name);

        public void Want(string name, float number) => settings.Set(WANTED + name, number);

        /// <summary>Has the program go by the number that the player wants.</summary>
        public void Use(string name) => settings.Set(name, Wanted(name));

        /// <summary>
        /// How far a number is on the way of its slider, in whole hundredths. One below 0 counts as the same one above
        /// it.
        /// </summary>
        /// <returns>0 for a setting that no slider moves.</returns>
        public float PercentOf(string name, float number)
        {
            if (!TryRange(name, out float lowest, out float highest))
            {
                return 0f;
            }

            float percent = ALL * (Math.Abs(number) - lowest) / (highest - lowest);
            return (int)(Math.Max(0f, Math.Min(ALL, percent)) + LOST);
        }

        /// <summary>Has a setting be so far on the way of its slider.</summary>
        /// <param name="isBelowZero">Whether the number gets a minus.</param>
        /// <returns>False, and nothing done, for a setting that no slider moves.</returns>
        public bool WantPercent(string name, float percent, bool isBelowZero = false)
        {
            if (!TryRange(name, out float lowest, out float highest))
            {
                return false;
            }

            float number = lowest + (highest - lowest) * percent / ALL;
            Want(name, isBelowZero ? -number : number);
            return true;
        }

        private bool TryRange(string name, out float lowest, out float highest) =>
            settings.TryRange(WANTED + name, out lowest, out highest) && lowest != highest;
    }
}
