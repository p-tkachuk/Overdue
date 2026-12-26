using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Dialogs
{
    /// <summary>The dialogs of one story.</summary>
    internal sealed class DialogsRun : IDialogsRun
    {
        // The entry that sets up a new game.
        private const int SETS_UP = 10001;

        private readonly Surroundings around;
        private readonly Story story;
        private readonly LevelNow level = new LevelNow();
        private readonly Entries entries = new Entries();
        private readonly Names names;
        private readonly DialogFiles files;
        private readonly EntryRunner runner;

        /// <summary>Reads the files whose entries last.</summary>
        public DialogsRun(Surroundings around, Story story)
        {
            this.around = around;
            this.story = story;
            names = new Names(around, story, level);
            files = new DialogFiles(around, entries, story.Open);
            runner = new EntryRunner(around, story, entries, files, names);
            files.ReadLasting();
        }

        public int PointedAt
        {
            get => level.PointedAt;
            set => level.PointedAt = value;
        }

        public int WindowInTurn => runner.Windows.InTurn;

        public Variables Variables => story.Variables;

        /// <summary>They stay from level to level, and no save has them.</summary>
        public TextLists Lists { get; } = new TextLists();

        public void SetUp() => Run(SETS_UP);

        public void Leave()
        {
            if (!level.IsEntered)
            {
                return;
            }

            runner.Windows.CloseAll();
            runner.Windows.DropAll();
            entries.ForgetLevel();
            story.Variables.ForgetLevel();
            story.Open.Files.Clear();
            level.IsEntered = false;
        }

        public void Enter(string mapName)
        {
            BeginLevel(mapName);
            files.Read(mapName);
            story.Open.LevelEntered = story.Played;
        }

        public void Continue(string mapName)
        {
            BeginLevel(mapName);
            files.ReadOpen();
            runner.Windows.GoOnFromSave();
        }

        public bool Run(string entry) => Run(NumberOf(entry));

        public bool Run(int entry) => runner.Run(entry);

        /// <summary>Which entry a text means; 0 for none.</summary>
        public int NumberOf(string entry) => EntryNumbers.Of(entry, names);

        /// <summary>Reads one more file.</summary>
        public void Read(string name) => files.Read(name);

        public void Frame()
        {
            runner.BeginFrame();
            if (around.Clock.Seconds != 0)
            {
                runner.Windows.RunAlways();
            }
        }

        public IReadOnlyList<WindowPage> Pages() => runner.Windows.Pages();

        public void Choose(int window, int choice) => runner.Windows.Choose(window, choice);

        public void GoOn(int window) => runner.Windows.GoOn(window);

        public void Close(int window) => runner.Windows.Close(window);

        public void CloseAll() => runner.Windows.CloseAll();

        public double Number(string name) => names.Number(name);

        public void Set(string name, double number) => names.Set(name, number);

        public string Text(string name) => names.Text(name);

        public void Set(string name, string text) => names.Set(name, text);

        private void BeginLevel(string mapName)
        {
            level.Name = mapName;
            level.IsEntered = true;
        }
    }
}
