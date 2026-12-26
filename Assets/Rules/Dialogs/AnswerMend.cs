using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Has a switch read an answer that it got under a name such as "@open" where it asks for "open", which nothing
    /// ever sets.
    /// </summary>
    internal static class AnswerMend
    {
        // How the names begin that are forgotten with the level.
        private const string LEVELS_OWN = "@";

        private const char BEFORE_TEXT = '=';

        /// <param name="read">All that was read from a file.</param>
        public static void Apply(List<Entry> read)
        {
            List<SwitchCommand> all = read.OfType<SwitchEntry>().SelectMany(one => WithAllBelow(one.Commands)).ToList();
            HashSet<string> set = ToSet(all.SelectMany(NamesSetBy).Concat(all.SelectMany(WordsOf)));
            for (int index = 0; index < read.Count; index++)
            {
                if (read[index] is SwitchEntry entry)
                {
                    HashSet<string> answers = ToSet(
                        WithAllBelow(entry.Commands).SelectMany(WordsOf)
                            .Where(word => word.StartsWith(LEVELS_OWN, StringComparison.Ordinal))
                            .Select(word => word.Substring(LEVELS_OWN.Length)).Where(name => !set.Contains(name)));
                    read[index] = answers.Count == 0 ? entry : Mended(entry, answers);
                }
            }
        }

        private static SwitchEntry Mended(SwitchEntry entry, HashSet<string> answers)
        {
            string Rename(string name) => answers.Contains(name.Trim()) ? LEVELS_OWN + name.Trim() : name;
            return new SwitchEntry(entry.Number, entry.Commands.Select(one => one.Renamed(Rename)).ToArray());
        }

        private static IEnumerable<string> WordsOf(SwitchCommand command) =>
            command.Kind == CommandKind.Line && command.Text != null
                ? LineWord.Part(command.Text).Select(word => word.Text) : Enumerable.Empty<string>();

        private static IEnumerable<string> NamesSetBy(SwitchCommand command)
        {
            if (command.Text != null && command.Kind == CommandKind.Set)
            {
                yield return Names.SetBy(command.Text);
            }
            else if (command.Text != null && command.Kind == CommandKind.SetText)
            {
                yield return command.Text.Split(BEFORE_TEXT)[0].Trim();
            }
        }

        private static IEnumerable<SwitchCommand> WithAllBelow(IEnumerable<SwitchCommand> commands) =>
            commands.SelectMany(one => WithAllBelow(one.Held.Concat(one.Otherwise)).Prepend(one));

        private static HashSet<string> ToSet(IEnumerable<string> names) =>
            new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
    }
}
