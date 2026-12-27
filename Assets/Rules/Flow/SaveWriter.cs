using System;
using Overdue.Levels;
using Overdue.Saves;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Flow
{
    /// <summary>Writes saves, those of the user and those with which a scene begins.</summary>
    internal sealed class SaveWriter
    {
        // The two texts in which the dialogs say what the map is called.
        private const string MAP_TITLE = "MapLoadDestination$";
        private const string MAP_DESCRIPTION = "MapSaveDesc$";

        private const string LINE_FEED = "\n";

        private readonly OwnFiles ownFiles;
        private readonly ISaves saves;
        private readonly ISettings settings;
        private readonly Action<string> log;

        public SaveWriter(OwnFiles ownFiles, ISaves saves, ISettings settings, Action<string> log)
        {
            this.ownFiles = ownFiles;
            this.saves = saves;
            this.settings = settings;
            this.log = log;
        }

        /// <summary>Saves for the user, with the picture or without one.</summary>
        /// <param name="level">Null for none, which cannot be saved.</param>
        /// <param name="picture">Null for none.</param>
        /// <returns>False when it could not be done. Then the slot has what it had.</returns>
        public bool Write(Story story, Level level, int slot, byte[] picture)
        {
            string user = settings.User;
            if (level == null || user == null || !SavePath.IsSlot(slot))
            {
                log($"Nothing can be saved into slot {slot} of \"{user}\" now.");
                return false;
            }

            if (!ownFiles.TryWrite(SavePath.Of(user, slot), saves.Write(story, level, CommentOf(story, level))))
            {
                return false;
            }

            // An old picture would show another game.
            string pathOfPicture = SavePath.OfPicture(user, slot);
            if (picture == null || !ownFiles.TryWrite(pathOfPicture, picture))
            {
                ownFiles.Delete(pathOfPicture);
            }

            return true;
        }

        /// <summary>Saves for a scene that begins, into the slot of its number.</summary>
        /// <returns>False when it could not be done.</returns>
        public bool WriteScene(Story story, Level level, int number, string title, string script) =>
            ownFiles.TryWrite(
                SavePath.Of(SavePath.GAMES_OWN, number), saves.Write(story, level, title + LINE_FEED + script));

        private static string CommentOf(Story story, Level level)
        {
            string title = story.Variables.Text(MAP_TITLE);
            string description = story.Variables.Text(MAP_DESCRIPTION);
            if (string.IsNullOrEmpty(title))
            {
                return string.IsNullOrEmpty(description) ? level.Map.Name : description;
            }

            return string.IsNullOrEmpty(description) ? title : title + LINE_FEED + description;
        }
    }
}
