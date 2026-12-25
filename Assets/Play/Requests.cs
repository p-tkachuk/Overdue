using System;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Settings;

namespace Overdue.Play
{
    /// <summary>
    /// Hands on what a part asks of those it does not know. What nobody carries out yet is only logged: talks, battles,
    /// what is picked up, and the ways to other maps.
    /// </summary>
    internal sealed class Requests : IRequests
    {
        private readonly IConsole console;
        private readonly Action<string> log;

        public Requests(IConsole console, Action<string> log)
        {
            this.console = console;
            this.log = log;
        }

        public void RunLine(string line) => console.Add(line);

        public void RunEntry(string entry) => log($"Entry {entry} of the dialogs is asked for.");

        public void Go(string mapName, string start) => log($"The map \"{mapName}\" is asked for, at \"{start}\".");

        public void Fight(string battle) => log($"The battle \"{battle}\" is asked for.");

        public void Talk(Entity with, string entry) =>
            log($"Entry {entry} of the dialogs is asked for, with {NameOf(with)}.");

        public void PickUp(Entity thing) => log($"{NameOf(thing)} is to be picked up.");

        private static string NameOf(Entity entity) => $"{entity.Kind?.Name ?? "somebody"} {entity.Number}";
    }
}
