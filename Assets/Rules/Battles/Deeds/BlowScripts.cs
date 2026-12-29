using System;
using Overdue.Files;
using Overdue.Settings;

namespace Overdue.Battles
{
    /// <summary>Finds the scripts that records name for blows, in the folder of the class of who strikes.</summary>
    internal sealed class BlowScripts
    {
        private const string FILE_FOLDER = "scripts/", FILE_ENDING = ".s";

        // The scripts of blows are called by a class and what comes from here on.
        private const string BLOW = "_atak";

        private readonly IGameFiles files;
        private readonly Choices choices;

        /// <param name="choices">
        /// Whether a script is found too whose record has not quite the class of its files.
        /// </param>
        public BlowScripts(IGameFiles files, Choices choices)
        {
            this.files = files;
            this.choices = choices;
        }

        /// <param name="name">As the record has it. There need not be a script of that name.</param>
        public string Of(Fighter by, string name)
        {
            string script = DeedClass.Script(by, name);
            int blow = name.IndexOf(BLOW, StringComparison.OrdinalIgnoreCase);
            if (!choices.MendsBattles || blow < 0 || IsThere(script))
            {
                return script;
            }

            string byClass = DeedClass.Script(by, DeedClass.Of(by) + name.Substring(blow));
            return IsThere(byClass) ? byClass : script;
        }

        private bool IsThere(string script) => files.TryRead(FILE_FOLDER + script + FILE_ENDING, out _);
    }
}
