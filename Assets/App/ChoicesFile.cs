using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Overdue.Settings;
using UnityEngine;

namespace Overdue.App
{
    /// <summary>
    /// The player's <see cref="Choices"/> between runs: a text file of ours, outside the game's folder, with one line
    /// for each, its name and 0 or 1.
    /// </summary>
    public sealed class ChoicesFile
    {
        private readonly string path;

        public ChoicesFile(string path)
        {
            this.path = path;
        }

        /// <summary>The choices as kept; as they are at first when there are none or they cannot be read.</summary>
        public Choices Read()
        {
            try
            {
                return Parse(File.Exists(path) ? File.ReadAllText(path) : string.Empty);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The choices could not be read: {error.Message}");
                return new Choices();
            }
        }

        public void Write(Choices choices)
        {
            try
            {
                File.WriteAllText(path, Format(choices));
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The choices could not be kept: {error.Message}");
            }
        }

        /// <summary>
        /// Reads the file's text. Unknown lines and values are left out, and what is missing stays as it is at first.
        /// </summary>
        public static Choices Parse(string text)
        {
            var choices = new Choices();
            foreach (string line in text.Split('\n'))
            {
                string[] words = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length != 2 || !int.TryParse(words[1], NumberStyles.Integer, CultureInfo.InvariantCulture,
                    out int value))
                {
                    continue;
                }

                foreach ((string name, _, Action<Choices, bool> set) in Entries())
                {
                    if (string.Equals(words[0], name, StringComparison.OrdinalIgnoreCase))
                    {
                        set(choices, value != 0);
                    }
                }
            }

            return choices;
        }

        /// <summary>The file's text.</summary>
        public static string Format(Choices choices)
        {
            var text = new StringBuilder();
            foreach ((string name, Func<Choices, bool> get, _) in Entries())
            {
                text.Append(name).Append(' ').Append(get(choices) ? '1' : '0').Append('\n');
            }

            return text.ToString();
        }

        private static IEnumerable<(string Name, Func<Choices, bool> Get, Action<Choices, bool> Set)> Entries()
        {
            yield return ("skip_scenes", each => each.CanSkipScenes, (each, isOn) => each.CanSkipScenes = isOn);
            yield return ("smooth_pictures", each => each.HasSmoothPictures,
                (each, isOn) => each.HasSmoothPictures = isOn);
            yield return ("moving_billboards", each => each.HasMovingBillboards,
                (each, isOn) => each.HasMovingBillboards = isOn);
            yield return ("mend_sight", each => each.MendsSight, (each, isOn) => each.MendsSight = isOn);
            yield return ("mend_tower_door", each => each.MendsTowerDoor, (each, isOn) => each.MendsTowerDoor = isOn);
            yield return ("mend_misspelt_answers", each => each.MendsMisspeltAnswers,
                (each, isOn) => each.MendsMisspeltAnswers = isOn);
            yield return ("mend_stuck_door", each => each.MendsBlockedWays,
                (each, isOn) => each.MendsBlockedWays = isOn);
            yield return ("mend_quests", each => each.MendsQuests, (each, isOn) => each.MendsQuests = isOn);
            yield return ("mend_goals", each => each.MendsGoals, (each, isOn) => each.MendsGoals = isOn);
            yield return ("mend_bracelet", each => each.MendsBracelet, (each, isOn) => each.MendsBracelet = isOn);
            yield return ("mend_messages", each => each.MendsMessages, (each, isOn) => each.MendsMessages = isOn);
            yield return ("tell_of_gifts", each => each.TellsOfGifts, (each, isOn) => each.TellsOfGifts = isOn);
            yield return ("mend_missing_sounds", each => each.MendsMissingSounds,
                (each, isOn) => each.MendsMissingSounds = isOn);
            yield return ("mend_scene_music", each => each.MendsSceneMusic,
                (each, isOn) => each.MendsSceneMusic = isOn);
            yield return ("mend_scene_commands", each => each.MendsSceneCommands,
                (each, isOn) => each.MendsSceneCommands = isOn);
            yield return ("mend_battles", each => each.MendsBattles, (each, isOn) => each.MendsBattles = isOn);
            yield return ("mend_leftover_aim", each => each.MendsLeftoverAim,
                (each, isOn) => each.MendsLeftoverAim = isOn);
            yield return ("keep_all_in_autosaves", each => each.KeepsAllInAutosaves,
                (each, isOn) => each.KeepsAllInAutosaves = isOn);
            yield return ("play_whole_cinematics", each => each.PlaysWholeCinematics,
                (each, isOn) => each.PlaysWholeCinematics = isOn);
            yield return ("scroll_lists_by_wheel", each => each.ScrollsListsByWheel,
                (each, isOn) => each.ScrollsListsByWheel = isOn);
            yield return ("wait_for_screen", each => each.WaitsForScreen, (each, isOn) => each.WaitsForScreen = isOn);
        }
    }
}
