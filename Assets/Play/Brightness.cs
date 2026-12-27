using System;
using Overdue.Asking;
using Overdue.Settings;

namespace Overdue.Play
{
    /// <summary>
    /// How bright the whole picture is. It is the player's setting as it was last put to use, and two lines of the
    /// console go on from there. The setting itself stays, so the brightness is back when the menu has closed.
    /// </summary>
    internal sealed class Brightness
    {
        private const string SETTING = "u_gl_gamma";
        private const string IN_USE = "gl_gamma";
        private const float STEP = 0.1f;

        private readonly ISettings settings;

        /// <param name="commands">Get the two lines.</param>
        public Brightness(ISettings settings, ICommands commands)
        {
            this.settings = settings;
            settings.Add(IN_USE, settings.Text(SETTING));
            commands.Add("add_gamma_ten_percent", _ => Change(STEP));
            commands.Add("reduce_gamma_ten_percent", _ => Change(-STEP));
        }

        /// <summary>
        /// What the slider cannot be moved to is no brightness to play with, such as 0 for one that is no number.
        /// </summary>
        public float Value
        {
            get
            {
                float inUse = settings.Number(IN_USE);
                return inUse == InRange(inUse) ? inUse : settings.Start(SETTING);
            }
        }

        private void Change(float step) => settings.Set(IN_USE, InRange(Value + step));

        private float InRange(float value) => settings.TryRange(SETTING, out float lowest, out float highest)
            ? Math.Max(lowest, Math.Min(value, highest))
            : value;
    }
}
