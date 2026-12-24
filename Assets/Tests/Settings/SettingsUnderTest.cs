using System;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Settings;

namespace Overdue.Tests
{
    internal static class SettingsUnderTest
    {
        /// <param name="folder">Where the part writes. It need not be there yet.</param>
        public static (ISettings Settings, IKeys Keys, IConsole Console) Create(
            IGameFiles files, IGameTexts texts, ICommands commands, string folder, Action<string> log)
        {
            var system = new SettingsSystem(files, texts, commands, folder, log);
            return (system.Settings, system.Keys, system.Console);
        }
    }
}
