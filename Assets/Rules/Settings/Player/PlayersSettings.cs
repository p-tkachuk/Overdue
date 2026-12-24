using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Settings
{
    /// <summary>
    /// The settings of the user who plays: puts them to use, and reads and writes them with his keys.
    /// </summary>
    internal sealed class PlayersSettings : ISettings
    {
        private const string GAMES_OWN_LINES = "default.cfg";
        private const string DRIVER = "gl_driver";

        private readonly Variables variables;
        private readonly SettingTable table;
        private readonly PlayersKeys keys;
        private readonly LineRunner runner;
        private readonly ConfigFiles configs;
        private readonly SaveFiles saves;
        private readonly Action<string> log;

        public PlayersSettings(
            Variables variables,
            SettingTable table,
            PlayersKeys keys,
            LineRunner runner,
            ConfigFiles configs,
            SaveFiles saves,
            Action<string> log)
        {
            this.variables = variables;
            this.table = table;
            this.keys = keys;
            this.runner = runner;
            this.configs = configs;
            this.saves = saves;
            this.log = log;
            foreach (Setting setting in table.All)
            {
                Set(setting.Name, setting.Start);
            }
        }

        public int Changes => variables.Changes;

        public string User { get; private set; }

        public void Add(string name, string start)
        {
            if (!variables.Has(name))
            {
                variables.Set(name, start);
            }
        }

        public string Text(string name) => variables.Text(name);

        public float Number(string name) => (float)variables.Number(name);

        public void Set(string name, string value) => variables.Set(name, value);

        public void Set(string name, float value) => variables.Set(name, GameNumber.Write(value));

        public float Start(string setting) => table.TryFind(setting, out Setting found) ? found.Start : 0;

        public bool TryRange(string setting, out float lowest, out float highest)
        {
            bool hasRange = table.TryFind(setting, out Setting found) && found.HasRange;
            lowest = hasRange ? found.Lowest : 0;
            highest = hasRange ? found.Highest : 0;
            return hasRange;
        }

        public void Apply(SettingsFor use)
        {
            foreach (Setting setting in table.All)
            {
                if (setting.Use == use)
                {
                    Set(setting.Variable, Number(setting.Name));
                }
            }
        }

        public IReadOnlyList<string> Users() => saves.Owners()
            .Append(User)
            .Where(UserNames.IsAllowed)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        public bool IsUserName(string name) => UserNames.IsAllowed(name);

        public void Load(string user)
        {
            if (!UserNames.IsAllowed(user))
            {
                throw new ArgumentException($"Nobody can be called \"{user}\".", nameof(user));
            }

            if (UserNames.AreSame(user, User))
            {
                return;
            }

            if (User == null)
            {
                LoadCommon();
            }
            else
            {
                SaveWhatWasRead();
            }

            IReadOnlyList<string> files = saves.Read(user);
            foreach (string lines in files)
            {
                keys.ForgetChosen();
                CarryOut(lines);
            }

            User = user;
            Apply(SettingsFor.Program);
            if (files.Count == 0)
            {
                SaveWhatWasRead();
            }
        }

        public void Save()
        {
            if (User != null)
            {
                SaveEverybodys();
                SaveUsers();
            }
        }

        // Nobody has asked for this, so what could not be read stays as it is.
        private void SaveWhatWasRead()
        {
            if (!saves.IsUnread(UserNames.EVERYBODY))
            {
                SaveEverybodys();
            }

            if (!saves.IsUnread(User))
            {
                SaveUsers();
            }
        }

        private void SaveEverybodys() => saves.Write(UserNames.EVERYBODY, new SettingsText()
            .AddSettings(table.Everybodys, variables)
            .AddVariable(DRIVER, variables)
            .ToString());

        private void SaveUsers() => saves.Write(User, new SettingsText()
            .AddSettings(table.Users, variables)
            .AddKeys(keys)
            .ToString());

        // What is there for all users.
        private void LoadCommon()
        {
            if (configs.TryRead(GAMES_OWN_LINES, out string gamesLines))
            {
                CarryOut(gamesLines);
            }

            keys.RememberAsGames();
            foreach (string lines in saves.Read(UserNames.EVERYBODY))
            {
                CarryOut(lines);
            }
        }

        // At once, whatever waits on the console. The keys that they bind are the player's.
        private void CarryOut(string lines)
        {
            var run = new LineRun(keys, isHeedingWait: false, log);
            run.Lines.AddBehind(lines);
            runner.Run(run);
        }
    }
}
