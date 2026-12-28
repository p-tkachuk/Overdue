using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Overdue.Files;
using Overdue.Pictures;
using Overdue.Saves;
using Overdue.Settings;

namespace Overdue.Flow
{
    /// <summary>The saved games of the user.</summary>
    public sealed class SavedGames : ISavedGames
    {
        private readonly IPictures pictures;
        private readonly ISettings settings;
        private readonly Action<string> log;

        private readonly DiskFiles disk;
        private readonly SaveFiles saveFiles;
        private readonly SaveSummaries summaries;

        // The file of each game that somebody still has from a list: by then there can be another user, or a save of
        // ours in the place of the game's.
        private readonly ConditionalWeakTable<SavedGame, SaveFile> fileOf =
            new ConditionalWeakTable<SavedGame, SaveFile>();

        /// <param name="files">Asked for the saves that were made with the game.</param>
        /// <param name="saves">Reads what is in a save file.</param>
        /// <param name="pictures">Reads the pictures of the saves.</param>
        /// <param name="settings">Asked for the user.</param>
        /// <param name="folder">Where the program writes. It need not be there yet.</param>
        /// <param name="log">Takes a line for whoever looks for a mistake.</param>
        public SavedGames(
            IGameFiles files, ISaves saves, IPictures pictures, ISettings settings, string folder, Action<string> log)
        {
            this.pictures = pictures;
            this.settings = settings;
            this.log = log;
            disk = new DiskFiles(log);
            saveFiles = new SaveFiles(files, disk, folder);
            summaries = new SaveSummaries(disk, saves, log);
        }

        public IReadOnlyList<SavedGame> All()
        {
            string user = settings.User;
            if (user == null)
            {
                return Array.Empty<SavedGame>();
            }

            var found = new List<(SaveFile File, SaveSummary Summary)>();
            foreach (SaveFile file in saveFiles.Of(user))
            {
                if (summaries.TryGet(file, out SaveSummary summary))
                {
                    found.Add((file, summary));
                }
            }

            return found.OrderByDescending(one => one.Summary.Written).Select(one => GameOf(one.File, one.Summary))
                .ToArray();
        }

        public Picture PictureOf(SavedGame game)
        {
            if (!fileOf.TryGetValue(game, out SaveFile save) || !saveFiles.TryFindPicture(save, out string place)
                || !disk.TryRead(place, out byte[] content))
            {
                return null;
            }

            try
            {
                return pictures.Decode(save.PicturePath, content);
            }
            catch (Exception problem) when (problem is InvalidDataException || problem is IOException)
            {
                log($"{place} is no picture that can be read: {problem.Message}");
                return null;
            }
        }

        private SavedGame GameOf(SaveFile file, SaveSummary summary)
        {
            var game = new SavedGame(
                file.SaveName, file.Slot, summary.Comment, summary.Played, summary.Written.ToLocalTime(), file.Name);
            fileOf.Add(game, file);
            return game;
        }
    }
}
