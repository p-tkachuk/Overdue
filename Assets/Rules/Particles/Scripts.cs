using System;
using System.Collections.Generic;
using System.Threading;
using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Particles
{
    /// <summary>The scripts that were read, each once. May be asked from any thread.</summary>
    internal sealed class Scripts
    {
        private const string FOLDER = "particles/";
        private const string ENDING = ".apd";

        private readonly IGameFiles files;
        private readonly Action<string> log;
        private readonly Dictionary<string, Lazy<Script>> scripts =
            new Dictionary<string, Lazy<Script>>(StringComparer.OrdinalIgnoreCase);

        public Scripts(IGameFiles files, Action<string> log)
        {
            this.files = files;
            this.log = log;
        }

        /// <param name="name">As the game's data writes it, such as "town/chimney".</param>
        /// <returns>Null for one that is missing or broken, which is logged once.</returns>
        public Script Get(string name)
        {
            string path = FOLDER + name.Replace('\\', '/');
            if (!path.EndsWith(ENDING, StringComparison.OrdinalIgnoreCase))
            {
                path += ENDING;
            }

            Lazy<Script> script;
            lock (scripts)
            {
                if (!scripts.TryGetValue(path, out script))
                {
                    script = new Lazy<Script>(() => Read(path), LazyThreadSafetyMode.ExecutionAndPublication);
                    scripts.Add(path, script);
                }
            }

            return script.Value;
        }

        private Script Read(string path)
        {
            if (!files.TryRead(path, out byte[] file))
            {
                log($"The script {path} is missing.");
                return null;
            }

            Script script = ScriptReader.Read(GameText.ENCODING.GetString(file), out string problem);
            if (script == null)
            {
                log($"The script {path} is broken: {problem}.");
            }

            return script;
        }
    }
}
