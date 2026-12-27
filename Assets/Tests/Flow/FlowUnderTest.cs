using System;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Holding;
using Overdue.Maps;
using Overdue.Saves;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    internal static class FlowUnderTest
    {
        public static IFlow Create(
            IGameFiles files, IGameTexts texts, IMaps maps, ISaves saves, ISettings settings, IKeys keys,
            IConsole console, ICommands commands, IRequests requests, IMachine machine, Holds holds, Clock clock,
            string folder, Action<string> log) =>
            new FlowSystem(
                files, texts, maps, saves, settings, keys, console, commands, requests, machine, holds, clock, folder,
                log);
    }
}
