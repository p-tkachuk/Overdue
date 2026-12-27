using System.Globalization;
using System.Numerics;
using Overdue.Asking;
using Overdue.Dialogs;

namespace Overdue.Skills
{
    /// <summary>Has the view look at a thing, by the lines that a dialog would write for it.</summary>
    internal sealed class ThingView
    {
        // Never with an exponent, which not everybody reads.
        private const string PLAIN = "0.######";

        private readonly ICommands commands;
        private readonly IDialogsRun dialogs;

        public ThingView(ICommands commands, IDialogsRun dialogs)
        {
            this.commands = commands;
            this.dialogs = dialogs;
        }

        public void GoTo(Vector3 place)
        {
            Run($"cam_to {Written(place.X)} {Written(place.Y)} {Written(place.Z)}");
            Run("cam_from playerchar0");
            Run("cam_set cam_lift 0");
            Run("cam_set cam_fardist 72");
            Run("cam_set cam_lagfactor 100");
            Run("cam_set cam_movespeed 100");
            Run("cam_set cam_pitch -30");
        }

        private void Run(string line) => commands.Run(new DialogLine(line, dialogs));

        // As a double, since some machines write only seven digits of a float.
        private static string Written(double number) => number.ToString(PLAIN, CultureInfo.InvariantCulture);
    }
}
