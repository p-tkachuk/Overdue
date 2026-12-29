using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Files;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Finds what a file names behind some commands, and runs none of them. It goes by the file alone and keeps
    /// nothing, so that it can be asked from another thread while the dialogs run.
    /// </summary>
    internal sealed class CalledWords
    {
        private readonly IGameFiles files;

        public CalledWords(IGameFiles files)
        {
            this.files = files;
        }

        /// <summary>
        /// Each word once that stands at one place behind the commands, wherever in the file they are called. The names
        /// of texts are left out.
        /// </summary>
        /// <param name="file">As dialogs name one.</param>
        /// <param name="commands">Their names, in any case.</param>
        /// <param name="argument">The place, 0 for the first word behind a command.</param>
        /// <returns>None for a file that is not there or is broken.</returns>
        public IReadOnlyCollection<string> Of(string file, IReadOnlyCollection<string> commands, int argument)
        {
            var called = new HashSet<string>(commands, StringComparer.OrdinalIgnoreCase);
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (LineWord[] words in CallsIn(file, called))
            {
                LineWord word = words.ElementAtOrDefault(argument);
                if (!string.IsNullOrEmpty(word.Text) && !word.IsNameOfText)
                {
                    found.Add(word.Text);
                }
            }

            return found;
        }

        /// <summary>All words behind a command, for each call that has no name of a text in it.</summary>
        /// <param name="file">As dialogs name one.</param>
        /// <param name="command">Its name, in any case.</param>
        /// <returns>None for a file that is not there or is broken.</returns>
        public IReadOnlyList<IReadOnlyList<string>> CallsOf(string file, string command) =>
            CallsIn(file, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { command })
                .Where(words => !words.Any(word => word.IsNameOfText))
                .Select(words => words.Select(word => word.Text).ToArray()).ToArray();

        // What stands behind the commands, call by call.
        private IEnumerable<LineWord[]> CallsIn(string file, HashSet<string> commands) =>
            Read(file).OfType<SwitchEntry>().SelectMany(entry => entry.AllCommands())
                .Select(LineOf).Where(line => line != null).Select(LineWord.Part)
                .Where(words => words.Count > 0 && commands.Contains(words[0].Text))
                .Select(words => words.Skip(1).ToArray());

        // The call that a command of a switch makes, with the name of what it calls before the arguments. Null for one
        // that calls nothing.
        private static string LineOf(SwitchCommand command) => command.Kind switch
        {
            CommandKind.Line => command.Text,
            CommandKind.PlayScene => $"{CommandRunner.PLAY_SCENE} {command.Text}",
            _ => null,
        };

        // Whoever reads a broken file to run it says so in the log.
        private IReadOnlyList<Entry> Read(string name)
        {
            try
            {
                return files.TryRead(DialogPath.Of(name), out byte[] file)
                    ? FileReader.Read(file) : (IReadOnlyList<Entry>)Array.Empty<Entry>();
            }
            catch (InvalidDataException)
            {
                return Array.Empty<Entry>();
            }
        }
    }
}
