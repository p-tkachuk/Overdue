using System;
using Overdue.Asking;
using Overdue.Chance;
using Overdue.Dialogs;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Makes what is tested. This is the only file of the tests that knows the name of the class.</summary>
    internal static class DialogsUnderTest
    {
        public static IDialogs Create(
            IGameFiles files, ISettings settings, IConsole console, ICommands commands, ICommands consoleCommands,
            IActing acting, Dice dice, Clock clock, Holds holds, Pointer pointer, Choices choices,
            Action<string> log) =>
            new DialogSystem(
                files, settings, console, commands, consoleCommands, acting, dice, clock, holds, pointer, choices, log);
    }
}
