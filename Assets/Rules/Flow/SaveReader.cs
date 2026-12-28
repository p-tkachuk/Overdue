using System;
using System.IO;
using Overdue.Files;
using Overdue.Saves;
using Overdue.Settings;

namespace Overdue.Flow
{
    /// <summary>Finds and reads the save that a line of the console names.</summary>
    internal sealed class SaveReader
    {
        private readonly IGameFiles files;
        private readonly OwnFiles ownFiles;
        private readonly ISaves saves;
        private readonly ISettings settings;
        private readonly Action<string> log;

        public SaveReader(
            IGameFiles files, OwnFiles ownFiles, ISaves saves, ISettings settings, Action<string> log)
        {
            this.files = files;
            this.ownFiles = ownFiles;
            this.saves = saves;
            this.settings = settings;
            this.log = log;
        }

        /// <summary>Null when there is none, or a broken one.</summary>
        public FoundSave Read(string name)
        {
            string path = SavePath.Of(name, settings.User);
            if (path == null)
            {
                log($"\"{name}\" is no name of a save.");
                return null;
            }

            try
            {
                return TryReadFile(path, out byte[] file, out bool isOurs)
                    ? new FoundSave(saves.Read(file), path, isOurs) : null;
            }
            catch (Exception problem) when (problem is InvalidDataException || problem is IOException)
            {
                log($"{path} is broken: {problem.Message}");
                return null;
            }
        }

        // If there is one of ours, the game's does not count, whatever is wrong with ours.
        private bool TryReadFile(string path, out byte[] file, out bool isOurs)
        {
            isOurs = ownFiles.Has(path);
            if (isOurs)
            {
                return ownFiles.TryRead(path, out file);
            }

            bool isThere = files.TryRead(path, out file);
            if (!isThere)
            {
                log($"There is no {path}.");
            }

            return isThere;
        }
    }
}
