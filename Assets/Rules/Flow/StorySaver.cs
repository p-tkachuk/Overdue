using System;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Flow
{
    /// <summary>
    /// Saves the story by itself on some of the ways into a map: where the dialogs have named the place, and else when
    /// nothing was saved like that for a while.
    /// </summary>
    internal sealed class StorySaver
    {
        // The setting in which the dialogs name a place that is to be saved.
        private const string NAMED = "storysave";

        // How long the story goes on without such a save, in seconds.
        private const int LONGEST = 900;

        private readonly SaveWriter writer;
        private readonly ISettings settings;
        private readonly Func<DateTime> now;

        // When the story was saved like that or taken from a save, or the player went his first way. Null before.
        private DateTime? last;

        // The save of that time, and what stood there before it, which counts again if it cannot be written.
        private SaveOnItsWay saving;
        private DateTime? before;

        /// <param name="now">The clock on the wall, in UTC.</param>
        public StorySaver(SaveWriter writer, ISettings settings, Func<DateTime> now)
        {
            this.writer = writer;
            this.settings = settings;
            this.now = now;
        }

        /// <summary>
        /// The player is about to go into a map, and all is still as it was. Saves the story if it is time for that.
        /// </summary>
        /// <param name="line">The line of the console that leads there.</param>
        /// <param name="story">Null for none.</param>
        /// <param name="level">The one that he leaves; null for none. Then nothing can be saved.</param>
        public void SetOut(string line, Story story, Level level)
        {
            ForgetIfNotWritten();
            DateTime time = now();
            string name = settings.Text(NAMED);
            if (!string.IsNullOrEmpty(name))
            {
                Save(name);
                settings.Set(NAMED, string.Empty);
            }
            else if (last == null)
            {
                last = time;
            }
            else if (time - last.Value >= TimeSpan.FromSeconds(LONGEST))
            {
                Save($"auto:{line.Substring(MapWords.COMMAND.Length)}|(autosave) {line}");
            }

            void Save(string said)
            {
                before = last;
                last = time;
                saving = writer.WriteStory(story, level, said, line, time);
                ForgetIfNotWritten();
            }
        }

        /// <summary>
        /// The player goes on with a save. A place that was named in the story before is none of its own.
        /// </summary>
        public void BeginAnew()
        {
            settings.Set(NAMED, string.Empty);
            last = now();
            saving = null;
        }

        // One that is still being written counts.
        private void ForgetIfNotWritten()
        {
            if (saving != null && saving.IsOver && !saving.IsWritten)
            {
                last = before;
                saving = null;
            }
        }
    }
}
