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
    /// Writes the saves of the user: those in a slot, and those of a story alone. Each has the game as it is when it is
    /// asked for, whatever becomes of that before the files are written.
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
        private readonly Choices choices;
        private readonly WorkBehind behind;
        private readonly Action<string> log;

        /// <param name="behind">Writes the files.</param>
        public SaveWriter(
            OwnFiles ownFiles, PhotographFiles photographFiles, ISaves saves, ISettings settings, Choices choices,
            WorkBehind behind, Action<string> log)
        {
            this.ownFiles = ownFiles;
            this.photographFiles = photographFiles;
            this.saves = saves;
            this.settings = settings;
            this.choices = choices;
            this.behind = behind;
            this.log = log;
        }

        /// <summary>
        /// Saves for the user, with the photographs of the story, and with the picture or without one.
        /// </summary>
        /// <param name="level">Null for none, which cannot be saved.</param>
        /// <param name="picture">Null for none.</param>
        public SaveOnItsWay Write(Story story, Level level, int slot, byte[] picture)
        {
            string user = settings.User;
            if (level == null || user == null || !SavePath.IsSlot(slot))
            {
                log($"Nothing can be saved into slot {slot} of \"{user}\" now.");
                return SaveOnItsWay.Impossible();
            }

            string path = SavePath.Of(user, slot);
            Photograph[] photographs = AllOf(story.Photographs);
            return Begin(path, saves.Write(story, level, CommentOf(story, level)), () =>
            {
                // An old picture would show another game.
                ownFiles.WriteOrDelete(SavePath.OfPicture(user, slot), picture);
                photographFiles.Write(SavePath.OfPhotographs(path), photographs);
            });
        }

        /// <summary>Saves the story alone for the user, on the way into another level.</summary>
        /// <param name="level">The one that he leaves; null for none, without which nothing can be saved.</param>
        /// <param name="said">What is said of it. Who is in the party comes behind that.</param>
        /// <param name="line">The line of the console that leads on.</param>
        /// <param name="now">By the clock on the wall, in UTC.</param>
        public SaveOnItsWay WriteStory(Story story, Level level, string said, string line, DateTime now)
        {
            string user = settings.User;
            if (level == null || user == null)
            {
                log($"The story of \"{user}\" cannot be saved on the way \"{line}\".");
                return SaveOnItsWay.Impossible();
            }

            bool keepsAll = choices.KeepsAllInAutosaves;
            string path = SavePath.OfStory(user, now);
            byte[] file = saves.Write(story, level, said + TellParty(story.Party), line, now, keepsAll);
            Photograph[] photographs = AllOf(story.Photographs);
            return Begin(path, file, () =>
            {
                if (keepsAll)
                {
                    photographFiles.Write(SavePath.OfPhotographsOfStory(path), photographs);
                }
            });
        }

        /// <param name="rest">Writes what lies beside the save, from another thread. Without the save it is not done.</param>
        private SaveOnItsWay Begin(string path, byte[] file, Action rest)
        {
            var save = new SaveOnItsWay();
            behind.Add($"Writing {path}", () =>
            {
                bool isWritten = false;
                try
                {
                    isWritten = ownFiles.TryWrite(path, file);
                    if (isWritten)
                    {
                        rest();
                    }
                }
                finally
                {
                    save.Finish(isWritten);
                }
            });
            return save;
        }

        // The story has others soon, but each of these stays as it is.
        private static Photograph[] AllOf(Photographs photographs) =>
            Enumerable.Range(0, Photographs.COUNT).Select(place => photographs[place]).ToArray();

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

    /// <summary>One save that the writer has begun. Another thread finishes it.</summary>
    internal sealed class SaveOnItsWay : ISaveOnItsWay
    {
        private volatile bool isWritten;
        private volatile bool isOver;

        public bool IsOver => isOver;

        public bool IsWritten => isOver && isWritten;

        /// <summary>One of which nothing is written.</summary>
        public static SaveOnItsWay Impossible()
        {
            var save = new SaveOnItsWay();
            save.Finish(false);
            return save;
        }

        /// <param name="isThere">Whether it is written.</param>
        public void Finish(bool isThere)
        {
            isWritten = isThere;
            isOver = true;
        }
    }
}
