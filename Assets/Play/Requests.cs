using System;
using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Settings;

namespace Overdue.Play
{
    /// <summary>
    /// Hands on what a part asks of those it does not know. What nobody carries out yet is only logged:
    /// battles, and lines of text on the screen.
    /// </summary>
    internal sealed class Requests : IRequests
    {
        private readonly IConsole console;
        private readonly Action<string> log;
        private readonly Action<string, string> go;
        private readonly Action<Vector3> throwLeader;
        private readonly Func<string, bool> runEntry;
        private readonly Func<Entity, string, bool> talk;
        private readonly Action<Entity> pickUp;

        /// <param name="go">Has the level left for a map and a start in it, once nobody is at work in it.</param>
        /// <param name="throwLeader">Throws the leader with a speed.</param>
        /// <param name="runEntry">Runs an entry of the dialogs, and says whether there is one.</param>
        /// <param name="talk">The same, with somebody whom the player has chosen.</param>
        /// <param name="pickUp">Has the leader take something that the player has chosen.</param>
        public Requests(
            IConsole console, Action<string> log, Action<string, string> go, Action<Vector3> throwLeader,
            Func<string, bool> runEntry, Func<Entity, string, bool> talk, Action<Entity> pickUp)
        {
            this.console = console;
            this.log = log;
            this.go = go;
            this.throwLeader = throwLeader;
            this.runEntry = runEntry;
            this.talk = talk;
            this.pickUp = pickUp;
        }

        public void RunLine(string line) => console.Add(line);

        public void RunEntry(string entry) => LogIfMissing(entry, runEntry(entry));

        public void Go(string mapName, string start) => go(mapName, start);

        public void Fight(string battle) => log($"The battle \"{battle}\" is asked for.");

        public void Talk(Entity with, string entry) => LogIfMissing(entry, talk(with, entry));

        public void PickUp(Entity thing) => pickUp(thing);

        public void Say(string message) => log($"The screen is to say \"{message}\".");

        public void Throw(Vector3 speed) => throwLeader(speed);

        private void LogIfMissing(string entry, bool isThere)
        {
            if (!isThere)
            {
                log($"There is no entry {entry} of the dialogs.");
            }
        }
    }
}
