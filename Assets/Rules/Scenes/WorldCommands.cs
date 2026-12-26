using System.Linq;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Movers;

namespace Overdue.Scenes
{
    /// <summary>
    /// The commands of a script that are for other parts: the dialogs, the console, and the things of a map.
    /// </summary>
    internal sealed class WorldCommands
    {
        private const string CLOSES_WINDOW = "ui_closewindow";
        private const string CLOSES_ALL_WINDOWS = "ui_closeallwindows";
        private const string SETS_VARIABLE = "gamevar";

        private readonly Level level;
        private readonly IMoversRun movers;
        private readonly IRequests requests;
        private readonly ICommands console;

        public WorldCommands(Level level, IMoversRun movers, Surroundings around)
        {
            this.level = level;
            this.movers = movers;
            requests = around.Requests;
            console = around.Console;
        }

        public void AddTo(CommandBook book)
        {
            book.Add("sequence", (run, command) => RunEntry(command.Text(0)));
            book.Add("closewindow", (run, command) => CloseWindow(command.Text(0)));
            book.Add("gamevar", (run, command) => console.Run(
                new ConsoleCall(SETS_VARIABLE, command.Arguments.ToArray())));
            book.Add("target", (run, command) => movers.UseNamed(command.Text(0)));
            book.Add("pathtarget", (run, command) => level.CalledCorner = command.Text(0));
            AddLine(book, "map", "map");
            AddLine(book, "sky", "sky");
            AddLine(book, "timescale", "timescale");
            AddLine(book, "fog", "gl_fog");
        }

        private void AddLine(CommandBook book, string name, string line) =>
            book.Add(name, (run, command) => requests.RunLine($"{line} {command.Text(0)}"));

        private void RunEntry(string entry)
        {
            if (!EntryNames.IsNone(entry))
            {
                requests.RunEntry(entry);
            }
        }

        private void CloseWindow(string entry) => console.Run(
            EntryNames.IsNone(entry) ? new ConsoleCall(CLOSES_ALL_WINDOWS) : new ConsoleCall(CLOSES_WINDOW, entry));
    }
}
