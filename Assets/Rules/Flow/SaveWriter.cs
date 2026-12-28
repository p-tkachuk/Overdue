using System;
using System.Globalization;
using System.Linq;
using Overdue.Levels;
using Overdue.Saves;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Flow
{
    /// <summary>
    /// Writes saves: those of the user, those with which a scene begins, and those of a story alone.
    /// </summary>
    internal sealed class SaveWriter
    {
        // The two texts in which the dialogs say what the map is called.
        private const string MAP_TITLE = "MapLoadDestination$";
        private const string MAP_DESCRIPTION = "MapSaveDesc$";

        private const string LINE_FEED = "\n";

        // What the comment on a story alone says of the party.
        private const string PARTY = "|Party: ";
        private const string BETWEEN_MEMBERS = ", ";

        private readonly OwnFiles ownFiles;
        private readonly PhotographFiles photographFiles;
        private readonly ISaves saves;
        private readonly ISettings settings;
        private readonly Action<string> log;

        public SaveWriter(
            OwnFiles ownFiles, PhotographFiles photographFiles, ISaves saves, ISettings settings, Action<string> log)
        {
            this.ownFiles = ownFiles;
            this.photographFiles = photographFiles;
            this.saves = saves;
            this.settings = settings;
            this.log = log;
        }

        /// <summary>
        /// Saves for the user, with the photographs of the story, and with the picture or without one.
        /// </summary>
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

            string path = SavePath.Of(user, slot);
            if (!ownFiles.TryWrite(path, saves.Write(story, level, CommentOf(story, level))))
            {
                return false;
            }

            // An old picture would show another game.
            ownFiles.WriteOrDelete(SavePath.OfPicture(user, slot), picture);
            photographFiles.Write(SavePath.OfPhotographs(path), story.Photographs);
            return true;
        }

        /// <summary>Saves for a scene that begins, into the slot of its number.</summary>
        /// <returns>False when it could not be done.</returns>
        public bool WriteScene(Story story, Level level, int number, string title, string script) =>
            ownFiles.TryWrite(
                SavePath.Of(SavePath.GAMES_OWN, number), saves.Write(story, level, title + LINE_FEED + script));

        /// <summary>Saves the story alone for the user, on the way into another level.</summary>
        /// <param name="level">The one that he leaves; null for none, without which nothing can be saved.</param>
        /// <param name="said">What is said of it. Who is in the party comes behind that.</param>
        /// <param name="line">The line of the console that leads on.</param>
        /// <param name="now">By the clock on the wall, in UTC.</param>
        /// <returns>False when it could not be done.</returns>
        public bool WriteStory(Story story, Level level, string said, string line, DateTime now)
        {
            string user = settings.User;
            if (level == null || user == null)
            {
                log($"The story of \"{user}\" cannot be saved on the way \"{line}\".");
                return false;
            }

            byte[] file = saves.Write(story, level, said + TellParty(story.Party), line, now);
            return ownFiles.TryWrite(SavePath.OfStory(user, now), file);
        }

        private static string TellParty(Party party) => party.Members.Count == 0
            ? string.Empty
            : PARTY + string.Join(BETWEEN_MEMBERS, party.Members.Select(
                member => string.Format(CultureInfo.InvariantCulture, "{0}({1})", member.Name, member.Level)));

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
