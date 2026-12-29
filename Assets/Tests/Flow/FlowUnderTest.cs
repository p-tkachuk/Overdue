using System;
using Overdue.Asking;
using Overdue.Dialogs;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Holding;
using Overdue.Maps;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Saves;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    internal static class FlowUnderTest
    {
        public static IFlow Create(
            IGameFiles files, IGameTexts texts, IMaps maps, ISaves saves, IPictures pictures, ISettings settings,
            IKeys keys, IConsole console, ICommands commands, IRequests requests, IMachine machine, Holds holds,
            Clock clock, Func<DateTime> now, string folder, IDialogs dialogs, Choices choices, Action<string> log) =>
            new FlowSystem(
                files, texts, maps, saves, pictures, settings, keys, console, commands, requests, machine, holds, clock,
                now, folder, dialogs, choices, log);

        public static ISavedGames CreateSavedGames(
            IGameFiles files, ISaves saves, IPictures pictures, ISettings settings, string folder,
            Action<string> log) =>
            new SavedGames(files, saves, pictures, settings, folder, log);

        public static IWaitPicture CreateWaitPicture(IPainter painter, IGameTexts texts, Clock clock) =>
            new WaitPicture(painter, texts, clock);
    }
}
