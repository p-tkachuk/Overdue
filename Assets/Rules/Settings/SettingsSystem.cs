using System;
using Overdue.Asking;
using Overdue.Files;

namespace Overdue.Settings
{
    /// <summary>
    /// The player's settings and keys, and the console that carries out the lines of the game's data.
    /// </summary>
    public sealed class SettingsSystem
    {
        /// <param name="commands">What other parts carry out. They may add to it later.</param>
        /// <param name="folder">Where the settings are written. It need not be there yet.</param>
        /// <param name="log">Takes a line for each thing that went wrong or that the player might want to read.</param>
        public SettingsSystem(
            IGameFiles files, IGameTexts texts, ICommands commands, string folder, Action<string> log)
        {
            var variables = new Variables();
            var aliases = new Aliases();
            var sets = new KeySets();
            var playersKeys = new PlayersKeys(sets.First);
            var buttons = new Buttons();
            var configs = new ConfigFiles(files, log);
            var ownCommands = new OwnCommands(variables, aliases, sets, configs, log);
            var runner = new LineRunner(ownCommands, buttons, commands, aliases, variables, log);
            var console = new GameConsole(runner, buttons, new LineRun(sets, isHeedingWait: true, log));
            Console = console;
            Keys = new GameKeys(sets, playersKeys, new PressedKeys(sets, console), buttons);
            var saves = new SaveFiles(files, folder, log);
            Settings = new PlayersSettings(
                variables, new SettingTable(texts), playersKeys, runner, configs, saves, log);
        }

        public ISettings Settings { get; }

        public IKeys Keys { get; }

        public IConsole Console { get; }
    }
}
