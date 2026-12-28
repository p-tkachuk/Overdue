using System;
using System.Globalization;
using System.Linq;
using Overdue.Asking;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Flow
{
    /// <summary>The lines of the console by which dialogs, scripts and keys lead the player somewhere.</summary>
    internal sealed class FlowLines
    {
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
            commands.Add(MapWords.COMMAND, GoToMap);
            commands.Add("loadgame", LoadGame);
            commands.Add("savegame", SaveGame);
            commands.Add("quit", call => machine.Quit());
        }

        private void GoToMap(ICall call)
        {
            var words = new MapWords(Enumerable.Range(0, call.Count).Select(call.Word).ToArray());
            WaitIf(next.AskForMap(
                $"{call.Name} {call.Rest}", words.MapName, words.Start, words.IsBetweenScenes));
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
