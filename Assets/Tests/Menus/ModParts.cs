using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Asking;
using Overdue.Basics;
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
    internal sealed class ModDesk : IMenuDesk
    {
        private readonly List<string> asked;
        private Action then;

        public ModDesk(ModBoard board, List<string> asked)
        {
            Board = board;
            this.asked = asked;
        }

        public Story Story { get; } = new Story();

        /// <summary>No game is played at first.</summary>
        public SaveHindrance WhyNotSave { get; set; } = SaveHindrance.NoGame;

        public bool HasSaved { get; set; }

        public IControlBoard Board { get; }

        /// <summary>Where the way out of the page leads; null while the frame leaves that to the key.</summary>
        public Control NextBar { get; set; }

        /// <summary>What was asked last; null for nothing.</summary>
        public Question Question { get; private set; }

        public void Ask(Question question)
        {
            Question = question;
            asked.Add($"ask {question.Text}");
        }

        public void Close(Action then)
        {
            this.then = then;
            asked.Add("close");
        }

        /// <summary>Nothing of the menu is there any more.</summary>
        public void BeGone() => then?.Invoke();

        public bool GoToNextBar()
        {
            Board.GoTo(NextBar);
            return NextBar != null;
        }

        public void Say(string text, float seconds) =>
            asked.Add(FormattableString.Invariant($"say {text} {seconds:0.###}"));

        public void Catch(Action<string> caught) => throw new NotSupportedException();
    }

    /// <summary>Each text is its name, with the values behind it: "Mods", "SelectedCinematic(1)".</summary>
    internal sealed class ModTexts : IGameTexts
    {
        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) =>
            values == null || values.Length == 0 ? name : $"{name}({string.Join(", ", values)})";

        public bool HasText(string name) => true;

        public byte[] Table(string name) => throw new NotSupportedException();
    }

    /// <summary>Has one setting, for more than plain pictures: a number, 1 at first.</summary>
    internal sealed class ModSettings : ISettings
    {
        public float Fancy { get; set; } = 1f;

        public int Changes => 0;

        public string User => "Eve";

        public float Number(string name) => name == "u_usefancy2dgraphics" ? Fancy : 0f;

        public string Text(string name) => Number(name).ToString(CultureInfo.InvariantCulture);

        public void Add(string name, string start) => throw new NotSupportedException();

        public void Set(string name, string value) => throw new NotSupportedException();

        public void Set(string name, float value) => throw new NotSupportedException();

        public float Start(string setting) => throw new NotSupportedException();

        public bool TryRange(string setting, out float lowest, out float highest) => throw new NotSupportedException();

        public void Apply(SettingsFor use) => throw new NotSupportedException();

        public IReadOnlyList<string> Users() => throw new NotSupportedException();

        public bool IsUserName(string name) => throw new NotSupportedException();

        public void Load(string user) => throw new NotSupportedException();

        public void Save() => throw new NotSupportedException();
    }

    /// <summary>The game's files, as texts by their paths.</summary>
    internal sealed class ModFiles : IGameFiles
    {
        public Dictionary<string, string> Texts { get; } =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string Folder => throw new NotSupportedException();

        public bool TryRead(string path, out byte[] file)
        {
            file = Texts.TryGetValue(path, out string text) ? GameText.ENCODING.GetBytes(text) : null;
            return file != null;
        }

        public bool TryFind(string path, out string place) => throw new NotSupportedException();

        public IReadOnlyList<string> List(string folder, string ending) => throw new NotSupportedException();

        public IReadOnlyList<string> Folders(string folder) => throw new NotSupportedException();
    }

    /// <summary>What the dialogs can call. The case of a name does not count.</summary>
    internal sealed class ModCommands : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> known =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        public void Add(string name, Action<ICall> command) => known.Add(name, command);

        public bool Has(string name) => known.ContainsKey(name);

        public bool Run(ICall call)
        {
            known[call.Name](call);
            return true;
        }
    }

    /// <summary>A command with its arguments. One that begins with a "$" is the name of the text behind that.</summary>
    internal sealed class ModCall : ICall
    {
        private readonly string[] words;

        public ModCall(string name, string[] words)
        {
            Name = name;
            this.words = words;
        }

        public string Name { get; }

        public int Count => words.Length;

        public string Rest => throw new NotSupportedException();

        public string Text(int index) => Word(index).TrimStart('$');

        public string Word(int index) => index < words.Length ? words[index] : string.Empty;

        public double Number(int index) => throw new NotSupportedException();

        public void Answer(int index, double value) => throw new NotSupportedException();

        public void Answer(int index, string text) => throw new NotSupportedException();
    }

    /// <summary>Notes the lines for the console.</summary>
    internal sealed class ModRequests : IRequests
    {
        private readonly List<string> asked;

        public ModRequests(List<string> asked)
        {
            this.asked = asked;
        }

        public void RunLine(string line) => asked.Add($"line {line}");

        public void RunEntry(string entry) => throw new NotSupportedException();

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public void Fight(string battle) => throw new NotSupportedException();

        public void Talk(Entity with, string entry) => throw new NotSupportedException();

        public void PickUp(Entity thing) => throw new NotSupportedException();

        public void Say(string message) => throw new NotSupportedException();

        public void Throw(Vector3 speed) => throw new NotSupportedException();
    }

    /// <summary>Has the scenes that were seen, and notes which one is watched.</summary>
    internal sealed class ModFlow : IFlow
    {
        private readonly List<string> asked;

        public ModFlow(List<string> asked)
        {
            this.asked = asked;
        }

        public List<SeenScene> Scenes { get; } = new List<SeenScene>();

        public IReadOnlyList<SeenScene> SeenScenes() => Scenes.ToList();

        public bool Watch(SeenScene scene)
        {
            asked.Add($"watch {scene.Number}");
            return true;
        }

        public SaveHindrance WhyNotSave() => throw new NotSupportedException("the desk knows it");

        public void Start() => throw new NotSupportedException();

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public bool BeginNewGame(Difficulty difficulty) => throw new NotSupportedException();

        public bool Load(string save, string entry = null) => throw new NotSupportedException();

        public Journey Take() => throw new NotSupportedException();

        public void Announce(string mapName) => throw new NotSupportedException();

        public void Enter(Story story, Level level) => throw new NotSupportedException();

        public void Frame() => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void AwaitFiles() => throw new NotSupportedException();

        public void Note(int number, string title, string script) => throw new NotSupportedException();

        public ISaveOnItsWay Save(int slot, byte[] picture = null) => throw new NotSupportedException();
    }

    /// <summary>Notes sounds.</summary>
    internal sealed class ModMachine : IMachine
    {
        private readonly List<string> asked;

        public ModMachine(List<string> asked)
        {
            this.asked = asked;
        }

        public void Play(SoundCue cue)
        {
            bool isEverywhere = cue.Place == null && cue.Source == null && !cue.IsLooped;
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
