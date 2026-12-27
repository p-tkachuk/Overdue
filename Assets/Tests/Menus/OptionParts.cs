using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Levels;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The frame of the menus as the page sees it. What is asked of it is in the stage's list.</summary>
    internal sealed class OptionDesk : IMenuDesk
    {
        private readonly List<string> asked;
        private Action<string> caught;

        public OptionDesk(OptionBoard board, List<string> asked)
        {
            Board = board;
            this.asked = asked;
        }

        public Story Story { get; } = new Story();

        public SaveHindrance WhyNotSave => SaveHindrance.None;

        public IControlBoard Board { get; }

        public bool IsUserFixed { get; set; }

        /// <summary>What is asked just now; null for nothing.</summary>
        public Question Question { get; private set; }

        /// <summary>Whether the next key is wanted.</summary>
        public bool IsCatching => caught != null;

        public void Say(string text, float seconds) => asked.Add(
            seconds == 0f ? "say nothing" : FormattableString.Invariant($"say {text} for {seconds}"));

        public void Ask(Question question)
        {
            Question = question;
            asked.Add($"ask {question.Text}");
        }

        /// <summary>The player chooses an answer, by its number from the left, from 0.</summary>
        public void Answer(int number)
        {
            Question question = Question;
            Question = null;
            question.Answers[number].Chosen?.Invoke();
        }

        public void Catch(Action<string> caught) => this.caught = caught;

        /// <summary>The key comes that was wanted.</summary>
        public void Bring(string key)
        {
            Action<string> wanted = caught;
            caught = null;
            wanted(key);
        }

        public void Close(Action then) => throw new NotSupportedException();
    }

    /// <summary>Each text is its name, with the values behind it: "Accept", "SelectToConfigure(LastItem, x)".</summary>
    internal sealed class OptionTexts : IGameTexts
    {
        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) =>
            values == null || values.Length == 0 ? name : $"{name}({string.Join(", ", values)})";

        public bool HasText(string name) => true;

        public byte[] Table(string name) => throw new NotSupportedException();
    }

    /// <summary>
    /// Settings that begin with their start, of which Eve plays. What is in use begins with the same numbers.
    /// </summary>
    internal sealed class OptionSettings : ISettings
    {
        private const string WANTED = "u_";

        private readonly Dictionary<string, float> numbers = new Dictionary<string, float>();
        private readonly SortedSet<string> written = new SortedSet<string>(StringComparer.Ordinal);

        private readonly Dictionary<string, (float Lowest, float Highest, float Start)> table =
            new Dictionary<string, (float, float, float)>
            {
                ["u_gl_gamma"] = (1f, 3f, 1.5f), ["u_msound_mastervolume"] = (0f, 2f, 0.5f),
                ["u_msound_ambientvolume"] = (0f, 2f, 0.4f), ["u_msound_interfacevolume"] = (0f, 2f, 0.7f),
                ["u_msound_dialogvolume"] = (0f, 2f, 0.8f), ["u_msound_musicvolume"] = (0f, 2f, 0.9f),
                ["u_e_sensitivity"] = (0f, 10f, 4f), ["u_e_m_yaw"] = (2f, 4f, 3f), ["u_e_m_pitch"] = (2f, 4f, -2.5f),
                ["u_e_cam_lagfactor"] = (0f, 50f, 10f), ["u_e_cam_fardist"] = (100f, 200f, 130f),
                ["u_e_cam_lift"] = (0f, 20f, 7f),
                ["u_i_sensitivity"] = (0f, 10f, 1f), ["u_i_m_yaw"] = (2f, 4f, 2.4f), ["u_i_m_pitch"] = (2f, 4f, 2.6f),
                ["u_i_cam_lagfactor"] = (0f, 50f, 20f), ["u_i_cam_fardist"] = (100f, 200f, 150f),
                ["u_i_cam_lift"] = (0f, 20f, 12f), ["u_i_cam_ih"] = (0f, 200f, 160f), ["u_i_cam_iv"] = (0f, 100f, 70f),
                ["u_i_cam_oh"] = (0f, 200f, 90f), ["u_i_cam_ov"] = (0f, 100f, 30f),
            };

        public OptionSettings()
        {
            foreach (string name in table.Keys)
            {
                Put(name, table[name].Start);
            }

            foreach ((string name, float number) in new[]
            {
                ("u_savealways", 0f), ("u_subtitles", 0f), ("u_gl_mode", 3f), ("u_vid_fullscreen", 0f),
                ("u_usefancy2dgraphics", 1f), ("u_msound_3d_provider", 2f),
            })
            {
                Put(name, number);
            }
        }

        public int Changes => 0;

        public string User { get; set; } = "Eve";

        /// <summary>Whether the sliders have a range at all.</summary>
        public bool HasRanges { get; set; } = true;

        /// <summary>Another part of the program sets a number, for the player and as what is in use.</summary>
        public void Put(string name, float number)
        {
            numbers[name] = number;
            numbers[name.Substring(WANTED.Length)] = number;
        }

        /// <summary>The same for one of the two.</summary>
        public void PutOnly(string name, float number) => numbers[name] = number;

        /// <summary>
        /// What was set since the last time, with the numbers as they are now and by their names: "gl_gamma 2;
        /// u_gl_gamma 2".
        /// </summary>
        public string Written()
        {
            string all = string.Join(
                "; ", written.Select(name => FormattableString.Invariant($"{name} {numbers[name]:0.##}")));
            written.Clear();
            return all;
        }

        public float Number(string name) => numbers.TryGetValue(name, out float number) ? number : 0f;

        public void Set(string name, float value)
        {
            numbers[name] = value;
            written.Add(name);
        }

        public string Text(string name) => Number(name).ToString("0.######", CultureInfo.InvariantCulture);

        public void Set(string name, string value) => Set(name, float.Parse(value, CultureInfo.InvariantCulture));

        public float Start(string setting) => table.TryGetValue(setting, out var row) ? row.Start : 0f;

        public bool TryRange(string setting, out float lowest, out float highest)
        {
            table.TryGetValue(setting, out var row);
            (lowest, highest) = (row.Lowest, row.Highest);
            return HasRanges && highest > lowest;
        }

        public void Add(string name, string start) => throw new NotSupportedException();

        public void Apply(SettingsFor use) => throw new NotSupportedException("the frame does that");

        public IReadOnlyList<string> Users() => throw new NotSupportedException();

        public bool IsUserName(string name) => throw new NotSupportedException();

        public void Load(string user) => throw new NotSupportedException();

        public void Save() => throw new NotSupportedException("the frame does that");
    }

    /// <summary>Eight lines, "line1" to "line8", and their keys.</summary>
    internal sealed class OptionKeys : IKeys
    {
        private const int LINES = 8;

        private readonly List<string> asked;

        public OptionKeys(List<string> asked)
        {
            this.asked = asked;
            for (int number = 1; number <= LINES; number++)
            {
                Give(number, string.Empty, string.Empty, string.Empty);
            }
        }

        public IReadOnlyList<string> Choosable { get; } =
            Enumerable.Range(1, LINES).Select(number => $"line{number}").ToArray();

        /// <summary>How often somebody asked for keys.</summary>
        public int Reads { get; private set; }

        public int InUse => throw new NotSupportedException();

        private Dictionary<string, string[]> Keys { get; } = new Dictionary<string, string[]>();

        /// <summary>Says which keys a line has, by its number from 1.</summary>
        public void Give(int number, params string[] keys) => Keys[$"line{number}"] = keys;

        public IReadOnlyList<string> KeysOf(string line)
        {
            Reads++;
            return Keys[line].ToArray();
        }

        /// <summary>The first has "p", "q" and "MOUSE2", the second "r", the others none.</summary>
        public IReadOnlyList<string> FirstKeysOf(string line)
        {
            Reads++;
            return line == "line1" ? new[] { "p", "q", "MOUSE2" }
                : new[] { line == "line2" ? "r" : string.Empty, string.Empty, string.Empty };
        }

        public void Choose(string line, IReadOnlyList<string> keys) =>
            asked.Add($"{line} gets {string.Join(",", keys)}");

        public void Press(string key) => throw new NotSupportedException();

        public void Release(string key) => throw new NotSupportedException();

        public ButtonState Button(string name) => throw new NotSupportedException();

        public string Line(int set, int key) => throw new NotSupportedException();

        public void Bind(string key, string line) => throw new NotSupportedException();

        public void Bind(int key, string line) => throw new NotSupportedException();

        public bool Push() => throw new NotSupportedException();

        public void Remove(int set) => throw new NotSupportedException();

        public void Restore() => throw new NotSupportedException();
    }

    /// <summary>Notes sounds, and where the pointer is put.</summary>
    internal sealed class OptionMachine : IMachine
    {
        private readonly List<string> asked;

        public OptionMachine(List<string> asked)
        {
            this.asked = asked;
        }

        public void Play(SoundCue cue)
        {
            bool isEverywhere = cue.Place == null && cue.Source == null;
            bool isRight = cue.Kind == SoundKind.Interface && isEverywhere && cue.Volume == 1f;
            string name = cue.Name.ToLowerInvariant().Replace("ui/gen/ui_gen_", string.Empty);
            asked.Add($"{(isRight ? "sound" : "wrong sound")} {name}");
        }

        public void MovePointer(Vector2 place) => throw new NotSupportedException();

        public void Photograph(int width, int height, Action<Picture> taken) => throw new NotSupportedException();

        public void Quit() => throw new NotSupportedException();

        public void Hush(Entity source) => throw new NotSupportedException();
    }
}
