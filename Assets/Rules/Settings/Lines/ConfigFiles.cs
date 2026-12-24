using System;
using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Settings
{
    /// <summary>The game's own files of lines.</summary>
    internal sealed class ConfigFiles
    {
        private const string FOLDER = "configs/";
        private const string ENDING = ".cfg";

        private static readonly char[] SLASHES = { '/', '\\' };

        private readonly IGameFiles files;
        private readonly Action<string> log;

        public ConfigFiles(IGameFiles files, Action<string> log)
        {
            this.files = files;
            this.log = log;
        }

        /// <summary>Reads a file's lines. One that is missing or cannot be read is a line in the log.</summary>
        /// <param name="name">Its name in the folder, with or without its ending.</param>
        public bool TryRead(string name, out string lines)
        {
            bool hasEnding = name.LastIndexOf('.') > name.LastIndexOfAny(SLASHES);
            string path = FOLDER + name + (hasEnding ? string.Empty : ENDING);
            lines = null;
            try
            {
                if (files.TryRead(path, out byte[] file))
                {
                    lines = GameText.ENCODING.GetString(file);
                }
                else
                {
                    log($"There is no file {path}.");
                }
            }
            catch (Exception trouble)
            {
                log($"{path} cannot be read: {trouble.Message}");
            }

            return lines != null;
        }
    }
}
