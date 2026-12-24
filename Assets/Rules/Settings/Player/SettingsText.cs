using System.Collections.Generic;
using System.Text;

namespace Overdue.Settings
{
    /// <summary>Puts together the lines of a file of settings, as the game itself writes them.</summary>
    internal sealed class SettingsText
    {
        private const string END_OF_LINE = "\r\n";

        private readonly StringBuilder text = new StringBuilder();

        public SettingsText AddSettings(IEnumerable<Setting> settings, Variables variables)
        {
            foreach (Setting setting in settings)
            {
                AddVariable(setting.Name, variables);
            }

            return this;
        }

        public SettingsText AddVariable(string name, Variables variables) => Add("set", name, variables.Text(name));

        /// <summary>Adds the keys that the player is shown for each line he can choose keys for.</summary>
        public SettingsText AddKeys(PlayersKeys keys)
        {
            foreach (string line in ChoosableLines.ALL)
            {
                foreach (string key in keys.KeysOf(line))
                {
                    if (key.Length > 0)
                    {
                        Add("bind", key, line);
                    }
                }
            }

            return this;
        }

        public override string ToString() => text.ToString();

        private SettingsText Add(string command, string name, string value)
        {
            text.Append(command).Append(' ').Append(name).Append(" \"").Append(value).Append('"').Append(END_OF_LINE);
            return this;
        }
    }
}
