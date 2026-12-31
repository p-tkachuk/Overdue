using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using Overdue.Asking;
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
    /// <summary>
    /// A page or a panel with two buttons that lead nowhere, "{name} a" at 300, 200 and "{name} b" 30 below; the users'
    /// are at 80, 300. What it is asked is in the stage's list, but for its frames, which are counted.
    /// </summary>
    internal sealed class MadePage : IMenuPage
    {
        private readonly List<string> asked;

        public MadePage(string name, List<string> asked, int x = 300, int y = 200)
        {
            Name = name;
            this.asked = asked;
            First = new PushButton(x, y) { Text = name + " a", Help = "about a", Width = 40, Height = 20 };
            Last = new PushButton(x, y + 30) { Text = name + " b", Help = "about b", Width = 40, Height = 20 };
        }

        public string Name { get; }

        public string Help => "about " + Name;

        public bool CanOpen { get; set; } = true;

        public bool HidesFoot { get; set; }

        public bool LetsPass { get; set; }

        public Control First { get; set; }

        public Control Last { get; set; }

        public IMenuDesk Desk { get; private set; }

        /// <summary>What it says when the player wants to go away, and what it could call instead.</summary>
        public bool IsLeft { get; set; } = true;

        public Action Go { get; private set; }

        public int Frames { get; private set; }

        /// <summary>The frames that it had whether it was shown or not.</summary>
        public int AllFrames { get; private set; }

        /// <summary>The key that it takes.</summary>
        public string Key { get; set; }

        /// <summary>What it does in its next frame.</summary>
        public Action InFrame { get; set; }

        public void Open(IMenuDesk desk)
        {
            Desk = desk;
            asked.Add($"open {Name}");
        }

        public void Show(int item)
        {
            asked.Add($"show {Name} {item}");
            new[] { First, Last }.Where(control => control != null).ToList().ForEach(Desk.Board.Add);
        }

        public void Hide()
        {
            asked.Add($"hide {Name}");
            new[] { First, Last }.Where(control => control != null).ToList().ForEach(Desk.Board.Remove);
        }

        public void Close() => asked.Add($"close {Name}");

        public void GoOn() => AllFrames++;

        public void Frame()
        {
            Frames++;
            Action action = InFrame;
            InFrame = null;
            action?.Invoke();
        }

        public bool Press(string key, HeldKeys held)
        {
            asked.Add($"{Name} {key}");
            return key == Key;
        }

        public bool MayLeave(bool closes, Action go)
        {
            asked.Add($"leave {Name} {(closes ? "out" : "to a page")}");
            Go = go;
            return IsLeft;
        }

        public void PaintUnder(List<Cutout> to) => to.Add(Mark(1f));

        public void PaintOver(List<Cutout> to) => to.Add(Mark(2f));

        // Under its controls 1, over them 2, at the left of its first control.
        private Cutout Mark(float height) =>
            new Cutout(new Vector2(First?.X ?? 0, 0f), new Vector2(First?.X ?? 0, height), Vector4.One);
    }

    /// <summary>Notes what the frame asks of the rest of the program, all in one list.</summary>
    internal sealed class MenuAsked : IMachine, IRequests, IFlow, ISettings
    {
        private readonly List<string> asked;

        public MenuAsked(List<string> asked)
        {
            this.asked = asked;
        }

        public SaveHindrance Hindrance { get; set; }

        public Dictionary<string, float> Numbers { get; } = new Dictionary<string, float>();

        public int Changes => 0;

        public string User => "Eve";

        public void Play(SoundCue cue) => asked.Add(
            $"{(cue.Kind == SoundKind.Interface && cue.Source == null && cue.Volume == 1f ? "sound" : "wrong sound")} "
            + cue.Name.ToLowerInvariant().Replace("ui/gen/ui_gen_", string.Empty).Replace(".wav", string.Empty));

        public void RunLine(string line) => asked.Add($"line {line}");

        public SaveHindrance WhyNotSave() => Hindrance;

        public float Number(string name) => Numbers.TryGetValue(name, out float number) ? number : 0f;

        public void Apply(SettingsFor use) => asked.Add($"apply {use}");

        void ISettings.Save() => asked.Add("save settings");

        public void MovePointer(Vector2 place) => throw new NotSupportedException();

        public void Hush(Entity source) => throw new NotSupportedException();

        public void Photograph(int width, int height, Action<Picture> taken) => throw new NotSupportedException();

        public void Quit() => throw new NotSupportedException();

        public void RunEntry(string entry) => throw new NotSupportedException();

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public void Fight(string battle) => throw new NotSupportedException();

        public void Talk(Entity with, string entry) => throw new NotSupportedException();

        public void PickUp(Entity thing) => throw new NotSupportedException();

        public void Say(string message) => throw new NotSupportedException();

        public void Throw(Vector3 speed) => throw new NotSupportedException();

        public void Start() => throw new NotSupportedException();

        public bool BeginNewGame(Difficulty difficulty) => throw new NotSupportedException();

        public bool Load(string save, string entry = null) => throw new NotSupportedException();

        public IReadOnlyList<SeenScene> SeenScenes() => throw new NotSupportedException();

        public bool Watch(SeenScene scene) => throw new NotSupportedException();

        public Journey Take() => throw new NotSupportedException();

        public void Announce(string mapName) => throw new NotSupportedException();

        public void Enter(Story story, Level level) => throw new NotSupportedException();

        public void Frame() => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void AwaitFiles() => throw new NotSupportedException();

        public void Note(int number, string title, string script) => throw new NotSupportedException();

        public ISaveOnItsWay Save(int slot, byte[] picture = null) => throw new NotSupportedException();

        public void Add(string name, string start) => throw new NotSupportedException();

        public string Text(string name) => throw new NotSupportedException();

        public void Set(string name, string value) => throw new NotSupportedException();

        public void Set(string name, float value) => throw new NotSupportedException();

        public float Start(string setting) => throw new NotSupportedException();

        public bool TryRange(string setting, out float lowest, out float highest) => throw new NotSupportedException();

        public IReadOnlyList<string> Users() => throw new NotSupportedException();

        public bool IsUserName(string name) => throw new NotSupportedException();

        public void Load(string user) => throw new NotSupportedException();
    }

    /// <summary>The console's table, which runs a line at once.</summary>
    internal sealed class MenuConsole : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> known =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        public void Add(string name, Action<ICall> command) => known.Add(name, command);

        public bool Has(string name) => known.ContainsKey(name);

        public bool Run(ICall call) => throw new NotSupportedException();

        public void Run(string line)
        {
            string[] words = line.Split(' ');
            known[words[0]](new Call(words));
        }

        private sealed class Call : ICall
        {
            private readonly string[] words;

            public Call(string[] words)
            {
                this.words = words;
            }

            public string Name => words[0];

            public int Count => words.Length - 1;

            public string Rest => string.Join(" ", words.Skip(1));

            public string Text(int index) => Word(index);

            public double Number(int index) => double.TryParse(
                Word(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : 0.0;

            public string Word(int index) => index < Count ? words[index + 1] : string.Empty;

            public void Answer(int index, double value) => throw new NotSupportedException();

            public void Answer(int index, string text) => throw new NotSupportedException();
        }
    }

    /// <summary>Each text is its name.</summary>
    internal sealed class MenuTexts : IGameTexts
    {
        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) => name;

        public bool HasText(string name) => true;

        public byte[] Table(string name) => throw new NotSupportedException();
    }

    /// <summary>The files that a test puts in, by their paths.</summary>
    internal sealed class MenuFiles : IGameFiles
    {
        private readonly Dictionary<string, string> files = new Dictionary<string, string>();

        public string Folder => throw new NotSupportedException();

        public void Put(string path, string text) => files[path] = text;

        public bool TryRead(string path, out byte[] file)
        {
            bool isThere = files.TryGetValue(path, out string text);
            file = isThere ? text.Select(letter => (byte)letter).ToArray() : null;
            return isThere;
        }

        public bool TryFind(string path, out string place) => throw new NotSupportedException();

        public IReadOnlyList<string> List(string folder, string ending) => throw new NotSupportedException();

        public IReadOnlyList<string> Folders(string folder) => throw new NotSupportedException();
    }
}
