using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Overdue.Asking;
using Overdue.Basics;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Pictures;
using Overdue.Saves;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Notes what is asked for.</summary>
    internal sealed class FlowRequests : IRequests, IMachine
    {
        public List<string> Entries { get; } = new List<string>();

        public int Quits { get; private set; }

        public void RunEntry(string entry) => Entries.Add(entry);

        public void Quit() => Quits++;

        public void RunLine(string line) => throw new NotSupportedException();

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public void Fight(string battle) => throw new NotSupportedException();

        public void Talk(Entity with, string entry) => throw new NotSupportedException();

        public void PickUp(Entity thing) => throw new NotSupportedException();

        public void Say(string message) => throw new NotSupportedException();

        public void Throw(Vector3 speed) => throw new NotSupportedException();

        public void Play(SoundCue cue) => throw new NotSupportedException();

        public void Hush(Entity source) => throw new NotSupportedException();

        public void MovePointer(Vector2 place) => throw new NotSupportedException();

        public void Photograph(int width, int height, Action<Picture> taken) => throw new NotSupportedException();
    }

    internal sealed class FlowMaps : IMaps
    {
        public FlowMaps(params string[] names)
        {
            Names = names;
        }

        public IReadOnlyList<string> Names { get; }

        public IMap Read(string name) => throw new NotSupportedException("Play reads the maps.");
    }

    /// <summary>Knows a user, and the variables that a test has.</summary>
    internal sealed class FlowSettings : ISettings
    {
        private readonly Dictionary<string, string> all;
        private readonly Func<string> user;

        public FlowSettings(Dictionary<string, string> all, Func<string> user)
        {
            this.all = all;
            this.user = user;
        }

        public int Changes => 0;

        public string User => user();

        public string Text(string name) => all.TryGetValue(name, out string text) ? text : string.Empty;

        public float Number(string name) => (float)LeadingNumber.Of(Text(name));

        public void Add(string name, string start) => throw new NotSupportedException();

        public void Set(string name, string value) => all[name] = value;

        public void Set(string name, float value) => throw new NotSupportedException();

        public float Start(string setting) => throw new NotSupportedException();

        public bool TryRange(string setting, out float lowest, out float highest) => throw new NotSupportedException();

        public void Apply(SettingsFor use) => throw new NotSupportedException();

        public IReadOnlyList<string> Users() => throw new NotSupportedException();

        public bool IsUserName(string name) => throw new NotSupportedException();

        public void Load(string user) => throw new NotSupportedException();

        public void Save() => throw new NotSupportedException();
    }

    /// <summary>
    /// Has a kind of files of its own: "picture 7" is one that is seven wide and one high. Any other file is broken.
    /// </summary>
    internal sealed class FlowPictures : IPictures
    {
        private const string FIRST = "picture ";

        public static byte[] FileOf(int width) => GameText.ENCODING.GetBytes(FIRST + width);

        public static Picture Of(int width) => new Picture(width, 1, new byte[width * Picture.PIXEL_SIZE], false);

        public Picture Missing => throw new NotSupportedException();

        public Picture Read(string name) => throw new NotSupportedException("It is no picture of the game's.");

        public Picture Decode(string path, byte[] file)
        {
            string text = GameText.ENCODING.GetString(file);
            return path.EndsWith(".tga", StringComparison.OrdinalIgnoreCase) && text.StartsWith(FIRST)
                ? Of(int.Parse(text.Substring(FIRST.Length))) : throw new InvalidDataException("It is no picture.");
        }

        public byte[] Write(Picture picture) => FileOf(picture.Width);
    }

    /// <summary>
    /// The keys 0 to 3. Each has a line of the player's to begin with: 0 and 1 for what he chooses keys for.
    /// </summary>
    internal sealed class FlowKeys : IKeys
    {
        public const int COUNT = 4;

        public FlowKeys()
        {
            Restore();
            Restores = 0;
        }

        /// <summary>The lines by set and key.</summary>
        public List<string[]> Sets { get; } = new List<string[]>();

        public int Restores { get; private set; }

        public int InUse => Sets.Count - 1;

        public IReadOnlyList<string> Choosable { get; } = new[] { "+walk", "+turn", "+hide" };

        public string Line(int set, int key) =>
            set >= 0 && set < Sets.Count && key >= 0 && key < COUNT ? Sets[set][key] : string.Empty;

        public void Bind(int key, string line)
        {
            if (key < COUNT)
            {
                Sets[InUse][key] = line;
            }
        }

        public bool Push()
        {
            Sets.Add(Sets[InUse].ToArray());
            return true;
        }

        public void Restore()
        {
            Restores++;
            Sets.Clear();
            Sets.Add(new[] { "+walk", "+turn", "menu", "map" });
        }

        public void Bind(string key, string line) => throw new NotSupportedException();

        public void Remove(int set) => throw new NotSupportedException();

        public void Press(string key) => throw new NotSupportedException();

        public void Release(string key) => throw new NotSupportedException();

        public ButtonState Button(string name) => throw new NotSupportedException();

        public IReadOnlyList<string> KeysOf(string line) => throw new NotSupportedException();

        public IReadOnlyList<string> FirstKeysOf(string line) => throw new NotSupportedException();

        public void Choose(string line, IReadOnlyList<string> keys) => throw new NotSupportedException();
    }

    /// <summary>
    /// Saves of a made-up kind: lines of text with the name of the map, the story's number "mark" and the comment. For a
    /// story alone there are its line, "mark", the time and the comment.
    /// </summary>
    internal sealed class FlowSaves : ISaves
    {
        private const string FIRST = "a save";
        private const string FIRST_OF_STORY = "a story";

        /// <summary>The keys that every save has that is read.</summary>
        public IReadOnlyList<IReadOnlyList<string>> Keys { get; set; } = new IReadOnlyList<string>[0];

        /// <summary>The file of dialogs that is open in every save that is read; null for none.</summary>
        public string OpenFile { get; set; }

        public static byte[] FileOf(string mapName, string comment, double mark = 0) =>
            GameText.ENCODING.GetBytes($"{FIRST}\n{mapName}\n{mark:0}\n{comment}");

        public static byte[] FileOfStory(string line, string comment, DateTime written, double mark = 0) =>
            GameText.ENCODING.GetBytes($"{FIRST_OF_STORY}\n{line}\n{mark:0}\n{written.Ticks}\n{comment}");

        public ISave Read(byte[] file)
        {
            string[] all = GameText.ENCODING.GetString(file).Split(new[] { '\n' }, 5);
            if (all.Length == 5 && all[0] == FIRST_OF_STORY)
            {
                return new FlowSave(null, all[4], double.Parse(all[2]), new IReadOnlyList<string>[0])
                {
                    Line = all[1], Written = new DateTime(long.Parse(all[3]), DateTimeKind.Utc),
                };
            }

            string[] lines = GameText.ENCODING.GetString(file).Split(new[] { '\n' }, 4);
            return lines.Length == 4 && lines[0] == FIRST
                ? new FlowSave(lines[1], lines[3], double.Parse(lines[2]), Keys) { OpenFile = OpenFile }
                : throw new InvalidDataException("It is no save.");
        }

        public byte[] Write(Story story, Level level, string comment) =>
            FileOf(level.Map.Name, comment, story.Variables.Number("mark"));

        /// <summary>Whether the last save of a story alone was to have what is gone.</summary>
        public bool KeptGone { get; private set; }

        public byte[] Write(
            Story story, Level level, string comment, string line, DateTime written, bool keepsGone = false)
        {
            KeptGone = keepsGone;
            return FileOfStory(line, comment, written, story.Variables.Number("mark"));
        }
    }

    internal sealed class FlowSave : ISave
    {
        private readonly double mark;

        public FlowSave(string mapName, string comment, double mark, IReadOnlyList<IReadOnlyList<string>> keys)
        {
            MapName = mapName;
            Comment = comment;
            this.mark = mark;
            Keys = keys;
        }

        public string MapName { get; }

        public string Line { get; set; }

        public DateTime? Written { get; set; }

        public string Comment { get; }

        public string OpenFile { get; set; }

        /// <summary>A second for each that the number "mark" says.</summary>
        public long Played => (long)mark * 1000;

        public IReadOnlyList<IReadOnlyList<string>> Keys { get; }

        public Story Story()
        {
            var story = new Story();
            story.Variables.Set("mark", mark);
            if (OpenFile != null)
            {
                story.Open.Files.Add(OpenFile);
            }

            return story;
        }

        public Level Level(IMap map) => throw new NotSupportedException("Play asks for it.");
    }
}
