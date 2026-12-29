using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Asking;
using Overdue.Chance;
using Overdue.Dialogs;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// The dialogs with everything round them made up: files, settings, a console, tables of commands and a part Talks
    /// that only note what they are asked, all in one list.
    /// </summary>
    internal sealed class DialogStage : IGameFiles, ISettings, IConsole, IActing
    {
        /// <summary>The name of the level that <see cref="Enter"/> enters.</summary>
        public const string LEVEL = "somewhere";

        /// <summary>What the dice begin with.</summary>
        public const int SEED = 7;

        private readonly Dictionary<string, byte[]> files =
            new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, string> settings =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public DialogStage()
        {
            Commands = new CommandDesk(this);
            ConsoleCommands = new CommandDesk(this);
            Dialogs = DialogsUnderTest.Create(
                this, this, this, Commands, ConsoleCommands, this, new Dice(SEED), Clock, Holds, Pointer, Choices,
                Log.Add);
        }

        /// <summary>The level's file, to be filled before the level is entered.</summary>
        public DialogFile Level { get; } = new DialogFile();

        /// <summary>
        /// What was asked for, in its order: "wave bob 3" for a command, "&gt; map there" for a line to the console,
        /// "begin 10001 ann bob" and the like for people and views.
        /// </summary>
        public List<string> Asked { get; } = new List<string>();

        public List<string> Log { get; } = new List<string>();

        public CommandDesk Commands { get; }

        public CommandDesk ConsoleCommands { get; }

        public Clock Clock { get; } = new Clock();

        public Holds Holds { get; } = new Holds();

        public Pointer Pointer { get; } = new Pointer();

        public Choices Choices { get; } = new Choices();

        public IDialogs Dialogs { get; }

        public Story Story { get; private set; } = new Story();

        public IDialogsRun Run { get; private set; }

        /// <summary>Whether the leader is taken from the player.</summary>
        public bool IsLeaderTaken => Holds.Of(Things.Leader) == Holder.Talk;

        /// <summary>The numbers of the windows that are open, by their places.</summary>
        public int[] Open => Story.Open.Windows.Select(one => one.Number).Where(one => one != 0).ToArray();

        /// <summary>The talks that windows asked for, and the views, as they came.</summary>
        public List<WindowTalk> Talks { get; } = new List<WindowTalk>();

        public List<WindowView> Views { get; } = new List<WindowView>();

        /// <summary>For each of the views who talks in its window; null for nobody.</summary>
        public List<WindowTalk> TalksOfViews { get; } = new List<WindowTalk>();

        public string Folder => string.Empty;

        public int Changes => 0;

        public string User => null;

        public void Add(string path, DialogFile file) => files[path] = file.Bytes();

        public void Add(string path, byte[] file) => files[path] = file;

        /// <summary>Begins a story and enters the level, whose file is written now.</summary>
        public DialogStage Enter() => Enter(LEVEL);

        /// <summary>The same for a level of another name.</summary>
        public DialogStage Enter(string name)
        {
            Add($"gameflow/{name}.ape", Level);
            Begin(Story);
            Run.Leave();
            Run.Enter(name);
            return this;
        }

        public void Begin(Story story)
        {
            Story = story;
            Run = Dialogs.Begin(story);
        }

        /// <summary>Runs an entry that has to be there.</summary>
        public void Do(string entry)
        {
            if (!Run.Run(entry))
            {
                throw new InvalidOperationException($"There is no entry {entry}.");
            }
        }

        /// <summary>One frame, in which so many milliseconds go by.</summary>
        public void Frame(int milliseconds = 20)
        {
            Clock.Advance(milliseconds / 1000f, false, false);
            Story.Played += milliseconds;
            Run.Frame();
        }

        /// <summary>What was asked for since this was called last.</summary>
        public string[] Taken()
        {
            string[] all = Asked.ToArray();
            Asked.Clear();
            return all;
        }

        public WindowPage Page(string entry) =>
            Run.Pages().Single(one => one.Window == DialogFile.Number(entry));

        bool IGameFiles.TryRead(string path, out byte[] file) => files.TryGetValue(path, out file);

        bool IGameFiles.TryFind(string path, out string place) => throw new NotSupportedException();

        IReadOnlyList<string> IGameFiles.List(string folder, string ending) => throw new NotSupportedException();

        IReadOnlyList<string> IGameFiles.Folders(string folder) => throw new NotSupportedException();

        void ISettings.Add(string name, string start) => settings.TryAdd(name, start);

        string ISettings.Text(string name) => settings.TryGetValue(name, out string text) ? text : string.Empty;

        float ISettings.Number(string name) =>
            settings.TryGetValue(name, out string text) ? float.Parse(text, CultureInfo.InvariantCulture) : 0f;

        public void Set(string name, string value) => settings[name] = value;

        public void Set(string name, float value) => settings[name] = value.ToString(CultureInfo.InvariantCulture);

        float ISettings.Start(string setting) => throw new NotSupportedException();

        bool ISettings.TryRange(string setting, out float lowest, out float highest) =>
            throw new NotSupportedException();

        void ISettings.Apply(SettingsFor use) => throw new NotSupportedException();

        IReadOnlyList<string> ISettings.Users() => throw new NotSupportedException();

        bool ISettings.IsUserName(string name) => throw new NotSupportedException();

        void ISettings.Load(string user) => throw new NotSupportedException();

        void ISettings.Save() => throw new NotSupportedException();

        void IConsole.Add(string lines) => Asked.Add("> " + lines);

        void IConsole.Run() => throw new NotSupportedException();

        void IConsole.Wait() => throw new NotSupportedException();

        void IActing.Begin(int window, WindowTalk talk)
        {
            Talks.Add(talk);
            Asked.Add($"begin {window}");
        }

        void IActing.End(int window, WindowTalk talk) => Asked.Add($"end {window}");

        void IActing.Look(int window, WindowTalk talk, WindowView view)
        {
            Views.Add(view);
            TalksOfViews.Add(talk);
            Asked.Add($"look {window}");
        }

        void IActing.LookBack(int window, WindowView view) => Asked.Add($"look back {window}");
    }

    /// <summary>A table of commands. One that nobody has added is noted with its arguments as texts.</summary>
    internal sealed class CommandDesk : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> known =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        private readonly DialogStage stage;

        public CommandDesk(DialogStage stage) => this.stage = stage;

        /// <summary>The call that came last.</summary>
        public ICall Last { get; private set; }

        public void Add(string name, Action<ICall> command) => known.Add(name, command);

        public bool Has(string name) => known.ContainsKey(name);

        public bool Run(ICall call)
        {
            Last = call;
            if (known.TryGetValue(call.Name, out Action<ICall> command))
            {
                command(call);
                return true;
            }

            stage.Asked.Add(string.Join(" ", Enumerable.Range(0, call.Count).Select(call.Text).Prepend(call.Name)));
            return false;
        }

        /// <summary>Runs a line as the console does: its words are what they are.</summary>
        public void Say(params string[] words) => Run(new ConsoleCall(words));

        private sealed class ConsoleCall : ICall
        {
            private readonly string[] words;

            public ConsoleCall(string[] words) => this.words = words;

            public string Name => words[0];

            public int Count => words.Length - 1;

            public string Rest => string.Join(" ", words.Skip(1));

            public string Text(int index) => index < Count ? words[index + 1] : string.Empty;

            public double Number(int index) =>
                double.TryParse(Text(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                    ? number : 0.0;

            public string Word(int index) => Text(index);

            public void Answer(int index, double value) => throw new NotSupportedException();

            public void Answer(int index, string text) => throw new NotSupportedException();
        }
    }
}
