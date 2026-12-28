using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// Gathers the lines about one thing: in plain words where it is known what a key means, and "key = value" for all
    /// others.
    /// </summary>
    internal sealed class ItemDetails
    {
        private const int LONGEST_VALUE = 56;
        private const int MOST_OTHERS = 12;

        // A message of nothing but digits that is at least this long says how sparks fly, and is not to be read.
        private const int SHORTEST_SETTINGS = 16;

        // They say where and how it is drawn, which is seen.
        private static readonly IReadOnlyList<string> OF_LOOK = new[]
        {
            MapWords.CLASS, MapWords.PLACE, MapWords.ANGLES, MapWords.YAW, "offset", "scale", "newscaling", "rgb",
            "lighting", "alpha", "alphaflags", "scrollx", "scrolly", "scrollz",
        };

        private readonly IReadOnlyDictionary<string, string> words;
        private readonly ThingLinks links;
        private readonly List<string> lines = new List<string>();
        private readonly HashSet<string> told = new HashSet<string>(OF_LOOK, StringComparer.OrdinalIgnoreCase);

        public ItemDetails(IReadOnlyDictionary<string, string> words, ThingLinks links)
        {
            this.words = words;
            this.links = links;
            Add($"Class: {Clean(words.Text(MapWords.CLASS))}");

            // The number of a body means nothing to who reads this. Its yaw does, as it says which way a door goes.
            if (words.Body() > 0)
            {
                Hide(MapWords.MODEL);
                told.Remove(MapWords.YAW);
            }
        }

        public void Add(string line) => lines.Add(line);

        /// <summary>Leaves keys out of the "key = value" lines.</summary>
        public void Hide(params string[] keys) => told.UnionWith(keys);

        /// <summary>What stands behind a key, which is then not listed again.</summary>
        public string Take(string key)
        {
            told.Add(key);
            return words.Text(key).Trim();
        }

        /// <summary>Its name, and all that it is linked to.</summary>
        public void AddLinks()
        {
            string name = Take(MapWords.NAME);
            if (name.Length > 0)
            {
                Add($"Name (targetname): {Clean(name)}");
                string from = links.PointingAt(name);
                if (from.Length > 0)
                {
                    Add($"Targeted by: {from}");
                }
            }

            AddTarget(MapWords.TARGET, "Targets");
            AddTarget(ThingLinks.PATH_TARGET, "Targets on the way (pathtarget)");
            AddTarget(ThingLinks.KILL_TARGET, "Removes (killtarget)");
            string team = Take(ThingLinks.TEAM);
            if (team.Length > 0)
            {
                Add($"Team that moves together: {Clean(team)}, {links.SizeOfTeam(team)} in this map");
            }
        }

        /// <summary>The keys that lead to the dialogs and to the console.</summary>
        /// <param name="isPlain">See <see cref="ItemGroups.UseOf"/>.</param>
        public void AddUse(Func<string, bool> isPlain)
        {
            string entry = Take(MapWords.SEQUENCE);
            if (entry.Length > 0)
            {
                Add(isPlain(entry)
                    ? $"Made to be used, like any door without a name (sequence {Clean(entry)})"
                    : $"Entry of the dialogs (sequence): {Clean(entry)}");
            }

            AddIfThere(MapWords.SKILL_SEQUENCE, "Entry for a skill of the leader (wsequence)");
            AddIfThere(MapWords.COMMAND, "Line for the console (command)");
            AddIfThere(MapWords.TOUCH_COMMAND, "Line for the console when touched (touchconsole)");
        }

        public void AddMessage()
        {
            string message = Take(MapWords.MESSAGE);
            if (message.Length >= SHORTEST_SETTINGS && message.All(char.IsDigit))
            {
                Add($"message = {message.Substring(0, SHORTEST_SETTINGS)}... (settings, not words)");
            }
            else if (message.Length > 0)
            {
                Add($"message = {Clean(message)}");
            }
        }

        public void AddCondition() => AddIfThere(MapWords.CONDITION, "Only there when (spawncondition)");

        /// <summary>
        /// The lines so far, and then one for every key that was not told yet, in the order of the keys' names.
        /// </summary>
        public List<string> Finish()
        {
            List<string> others = words.Where(word => !told.Contains(word.Key) && !string.IsNullOrEmpty(word.Value))
                .OrderBy(word => word.Key, StringComparer.OrdinalIgnoreCase)
                .Select(word => $"{Clean(word.Key)} = {Clean(word.Value)}").ToList();
            lines.AddRange(others.Take(MOST_OTHERS));
            if (others.Count > MOST_OTHERS)
            {
                Add($"({others.Count - MOST_OTHERS} more keys)");
            }

            return lines;
        }

        /// <summary>On one line, and not too long.</summary>
        public static string Clean(string value, int longest = LONGEST_VALUE)
        {
            var text = new StringBuilder(value.Length);
            foreach (char letter in value)
            {
                text.Append(char.IsControl(letter) ? ' ' : letter);
            }

            string line = text.ToString().Trim();
            return line.Length <= longest ? line : line.Substring(0, longest) + "...";
        }

        private void AddIfThere(string key, string label)
        {
            string value = Take(key);
            if (value.Length > 0)
            {
                Add($"{label}: {Clean(value)}");
            }
        }

        private void AddTarget(string key, string label)
        {
            // Told in other words already, such as the target of an exit.
            if (told.Contains(key))
            {
                return;
            }

            string name = Take(key);
            if (name.Length > 0)
            {
                string named = links.Named(name);
                Add($"{label}: {Clean(name)} ({(named.Length > 0 ? named : "nothing here has that name")})");
            }
        }
    }
}
