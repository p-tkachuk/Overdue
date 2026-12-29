using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Has a level get its music where a line that asks for it is misspelt, or is left out for the sake of a scene.
    /// </summary>
    internal static class MusicLineMend
    {
        private const string PLAYS = "playlevelmusic";
        private const string PAUSES = "pauselevelmusic";
        private const char SLASH = '/';
        private const char BLANK = ' ';

        /// <param name="read">All that was read from a file.</param>
        public static void Apply(List<Entry> read)
        {
            foreach (SwitchEntry entry in read.OfType<SwitchEntry>())
            {
                Split(entry.Commands);
                foreach (SwitchCommand command in entry.AllCommands().ToList())
                {
                    Split(command.Held);
                    Split(command.Otherwise);
                    AddTrack(command);
                }
            }
        }

        // With a slash instead of the blank behind its name a line is no command.
        private static void Split(IList<SwitchCommand> commands)
        {
            for (int index = 0; index < commands.Count; index++)
            {
                SwitchCommand command = commands[index];
                if (Begins(command, PLAYS + SLASH))
                {
                    commands[index] = command.With(
                        PLAYS + BLANK + command.Text.Substring(PLAYS.Length + 1), command.Expression);
                }
            }
        }

        // One case has the music of the level begin, the other one silences what plays, which is still the track of the
        // level before. So the level's own begins there too, and waits.
        private static void AddTrack(SwitchCommand command)
        {
            SwitchCommand plays = command.Otherwise.FirstOrDefault(one => Begins(one, PLAYS + BLANK));
            SwitchCommand pauses = command.Held.FirstOrDefault(one => Begins(one, PAUSES));
            if (plays != null && pauses != null && !command.Held.Any(one => Begins(one, PLAYS)))
            {
                command.Held.Insert(command.Held.IndexOf(pauses), plays);
            }
        }

        private static bool Begins(SwitchCommand command, string text) =>
            command.Kind == CommandKind.Line && command.Text != null
            && command.Text.StartsWith(text, StringComparison.OrdinalIgnoreCase);
    }
}
