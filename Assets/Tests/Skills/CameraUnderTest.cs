using System;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Skills;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Makes what the tests of the photo camera are about.</summary>
    internal static class CameraUnderTest
    {
        public static IPhotoCamera Create(
            IPainter painter, IGameTexts texts, IKeys keys, IConsole console, ILens lens, IMachine machine, Views views,
            Holds holds, Clock clock, ICommands dialogs, ICommands consoleCommands, Choices choices,
            Action<string> log) =>
            new PhotoCamera(
                painter, texts, keys, console, lens, machine, views, holds, clock, dialogs, consoleCommands,
                choices, log);
    }
}
