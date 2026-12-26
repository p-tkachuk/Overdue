using System;
using System.IO;
using Overdue.Cutscenes;
using Overdue.Files;

namespace Overdue.Scenes
{
    /// <summary>Finds scripts by the names that the game's data has for them, and reads them.</summary>
    internal sealed class ScriptFiles
    {
        private const string FOLDER = "scripts/";
        private const string ENDING = ".s";

        private readonly IGameFiles files;
        private readonly ICutscenes cutscenes;
        private readonly LogOnce log;

        public ScriptFiles(IGameFiles files, ICutscenes cutscenes, LogOnce log)
        {
            this.files = files;
            this.cutscenes = cutscenes;
            this.log = log;
        }

        /// <summary>Reads a script. One that is not there or has to be refused is a line in the log.</summary>
        public bool TryRead(string name, out ICutscene script)
        {
            string path = FOLDER + name + (name.EndsWith(ENDING, StringComparison.OrdinalIgnoreCase) ? "" : ENDING);
            script = null;
            if (!files.TryRead(path, out byte[] file))
            {
                log.Say($"There is no script {path}.");
                return false;
            }

            try
            {
                script = cutscenes.Read(file);
                return true;
            }
            catch (InvalidDataException error)
            {
                log.Say($"The script {path} is broken: {error.Message}");
                return false;
            }
        }
    }
}
