using System;
using System.Collections.Generic;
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
        private readonly ISettings settings;
        private readonly SaveFiles saveFiles;
        private readonly SaveSummaries summaries;
        private readonly SavePictures pictures;

        // That of each game that somebody still has from a list: by then there can be another user, or a save of ours in
        // the place of the game's.
        private readonly ConditionalWeakTable<SavedGame, SavePicture> pictureOf =
            new ConditionalWeakTable<SavedGame, SavePicture>();

        /// <param name="files">Asked for the saves that were made with the game.</param>
        /// <param name="saves">Reads what is in a save file.</param>
        /// <param name="pictures">Reads the pictures of the saves.</param>
        /// <param name="settings">Asked for the user.</param>
        /// <param name="folder">Where the program writes. It need not be there yet.</param>
        /// <param name="log">Takes a line for whoever looks for a mistake.</param>
        public SavedGames(
            IGameFiles files, ISaves saves, IPictures pictures, ISettings settings, string folder, Action<string> log)
        {
            this.settings = settings;
            var disk = new DiskFiles(log);
            saveFiles = new SaveFiles(files, disk, folder);
            summaries = new SaveSummaries(disk, saves, log);
            this.pictures = new SavePictures(saveFiles, disk, pictures, log);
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

            found = found.OrderByDescending(one => one.Summary.Written).ToList();
            IReadOnlyList<SavePicture> itsPictures = pictures.Of(found.Select(one => one.File).ToArray());
            return found.Select((one, at) => GameOf(one.File, one.Summary, itsPictures[at])).ToArray();
        }

        public Picture PictureOf(SavedGame game) =>
            pictureOf.TryGetValue(game, out SavePicture picture) ? picture.Value : null;

        private SavedGame GameOf(SaveFile file, SaveSummary summary, SavePicture picture)
        {
            var game = new SavedGame(
                file.SaveName, file.Slot, summary.Comment, summary.Played, summary.Written.ToLocalTime(), file.Name);
            pictureOf.Add(game, picture);
            return game;
        }
    }
}
