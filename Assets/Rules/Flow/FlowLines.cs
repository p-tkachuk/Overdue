using System;
using System.Globalization;
using Overdue.Asking;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Flow
{
    /// <summary>The lines of the console by which dialogs, scripts and keys lead the player somewhere.</summary>
    internal sealed class FlowLines
    {
        // What the name of a start begins with. The data has other words in its place, which mean nothing.
        private const string START = "from";
        private const string BETWEEN_SCENES = "cinematic";

        private readonly IFlow flow;
        private readonly NextJourney next;
        private readonly IConsole console;
        private readonly IMachine machine;
        private readonly Action<string> log;

        public FlowLines(IFlow flow, NextJourney next, IConsole console, IMachine machine, Action<string> log)
        {
            this.flow = flow;
            this.next = next;
            this.console = console;
            this.machine = machine;
            this.log = log;
        }

        public void AddTo(ICommands commands)
        {
            commands.Add("map", GoToMap);
            commands.Add("loadgame", LoadGame);
            commands.Add("savegame", SaveGame);
            commands.Add("quit", call => machine.Quit());
        }

        private void GoToMap(ICall call)
        {
            string second = call.Word(1);
            string start = second.StartsWith(START, StringComparison.OrdinalIgnoreCase) ? second : null;
            bool isBetweenScenes = call.Count > 1
                && call.Word(call.Count - 1).Equals(BETWEEN_SCENES, StringComparison.OrdinalIgnoreCase);
            WaitIf(next.AskForMap(call.Word(0), start, isBetweenScenes));
        }

        private void LoadGame(ICall call) => WaitIf(flow.Load(call.Word(0), call.Word(1)));

        private void SaveGame(ICall call)
        {
            if (call.Count == 1
                && int.TryParse(call.Word(0), NumberStyles.None, CultureInfo.InvariantCulture, out int slot))
            {
                flow.Save(slot);
            }
            else
            {
                log($"\"{call.Name} {call.Rest}\" names no slot to save into.");
            }
        }

        // The lines behind one that leads somewhere are meant for the next level.
        private void WaitIf(bool leadsSomewhere)
        {
            if (leadsSomewhere)
            {
                console.Wait();
            }
        }
    }
}
