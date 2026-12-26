using System;
using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Settings;

namespace Overdue.Play
{
    /// <summary>
    /// Hands on what a part asks of those it does not know. What nobody carries out yet is only logged: talks, battles,
    /// what is picked up, and lines of text on the screen.
    /// </summary>
    internal sealed class Requests : IRequests
    {
        private readonly IConsole console;
        private readonly Action<string> log;
        private readonly Action<string, string> go;
        private readonly Action<Vector3> throwLeader;
        private readonly Func<string, bool> runEntry;

        /// <param name="go">Has the level left for a map and a start in it, once nobody is at work in it.</param>
        /// <param name="throwLeader">Throws the leader with a speed.</param>
        /// <param name="runEntry">Runs an entry of the dialogs, and says whether there is one.</param>
        public Requests(
            IConsole console, Action<string> log, Action<string, string> go, Action<Vector3> throwLeader,
            Func<string, bool> runEntry)
        {
            this.console = console;
            this.log = log;
            this.go = go;
            this.throwLeader = throwLeader;
            this.runEntry = runEntry;
        }

        public void RunLine(string line) => console.Add(line);

        public void RunEntry(string entry)
        {
            if (!runEntry(entry))
            {
                log($"There is no entry {entry} of the dialogs.");
            }
        }

        public void Go(string mapName, string start) => go(mapName, start);

        public void Fight(string battle) => log($"The battle \"{battle}\" is asked for.");

        public void Talk(Entity with, string entry) =>
            log($"Entry {entry} of the dialogs is asked for, with {NameOf(with)}.");

        public void PickUp(Entity thing) => log($"{NameOf(thing)} is to be picked up.");

        public void Say(string message) => log($"The screen is to say \"{message}\".");

        public void Throw(Vector3 speed) => throwLeader(speed);

        private static string NameOf(Entity entity) => $"{entity.Kind?.Name ?? "somebody"} {entity.Number}";
    }
}
