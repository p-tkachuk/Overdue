using System;
using System.Linq;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>
    /// The commands by which dialogs and the console ask for scripts. Without a level they do nothing.
    /// </summary>
    internal sealed class SceneLines
    {
        // Where the words of an order stand.
        private const int SCRIPT = 0;
        private const int ENTRY = 2;
        private const int SOURCE = 3;
        private const int TARGET = 4;
        private const int SOURCE_NUMBER = 5;
        private const int TARGET_NUMBER = 6;
        private const int GLIDES_BACK = 7;

        private const string NOBODY = "null";
        private const string NO = "false";
        private const string ALL = "*";

        // A number that is not above this can mean an entity.
        private const int HIGHEST_NUMBER = 2047;

        // How many words of a chain are read.
        private const int MOST_CHAINED = 8;

        private readonly Func<LevelScenes> played;
        private readonly IRequests requests;

        /// <param name="played">Gives the scripts of the level; null while there is none.</param>
        public SceneLines(Func<LevelScenes> played, IRequests requests)
        {
            this.played = played;
            this.requests = requests;
        }

        public void AddToDialogs(ICommands dialogs)
        {
            Add(dialogs, "playscene", (scenes, call) => scenes.Play(OrderIn(scenes, call, false, false)));
            Add(dialogs, "loopscene", (scenes, call) => scenes.Play(OrderIn(scenes, call, false, true)));
            Add(dialogs, "playambient", (scenes, call) => scenes.Play(OrderIn(scenes, call, true, false)));
            Add(dialogs, "loopambient", (scenes, call) => scenes.Play(OrderIn(scenes, call, true, true)));
            Add(dialogs, "stopscene", (scenes, call) => Stop(scenes, call.Text(0), false));
            Add(dialogs, "stopambient", (scenes, call) => Stop(scenes, call.Text(0), true));
            Add(dialogs, "chainscripts", Chain);
            Add(dialogs, "UnlinkEntity", Unlink);
        }

        public void AddToConsole(ICommands console)
        {
            Add(console, "ui_playscene",
                (scenes, call) => scenes.Play(new SceneOrder(call.Text(SCRIPT)) { GlidesBack = true }));
            Add(console, "ui_chainscripts", Chain);
        }

        private void Add(ICommands table, string name, Action<LevelScenes, ICall> command) => table.Add(name, call =>
        {
            if (played() is LevelScenes scenes)
            {
                command(scenes, call);
            }
        });

        private SceneOrder OrderIn(LevelScenes scenes, ICall call, bool isAmbient, bool loops)
        {
            string entry = call.Word(ENTRY);
            return new SceneOrder(call.Text(SCRIPT))
            {
                IsAmbient = isAmbient,
                Loops = loops,
                GlidesBack = !Finder.IsSame(call.Word(GLIDES_BACK), NO),
                Then = EntryNames.IsNone(entry) ? (Action)null : () => requests.RunEntry(entry),
                Source = Find(scenes.Finder, call.Number(SOURCE_NUMBER), call.Text(SOURCE)),
                Target = Find(scenes.Finder, call.Number(TARGET_NUMBER), call.Text(TARGET)),
            };
        }

        // A number goes before a name.
        private static Entity Find(Finder finder, double number, string name) =>
            number >= 1 && number <= HIGHEST_NUMBER ? finder.ByNumber((int)number)
                : Finder.IsSame(name, NOBODY) ? null : finder.ByName(name);

        // A name means the scripts of both kinds.
        private static void Stop(LevelScenes scenes, string name, bool isAmbient) => scenes.StopAll(
            run => name == ALL ? run.Order.IsAmbient == isAmbient : run.IsNamed(name));

        private static void Chain(LevelScenes scenes, ICall call) => scenes.Chains.Add(
            string.Join(" ", Enumerable.Range(0, Math.Min(call.Count, MOST_CHAINED)).Select(call.Text)));

        private static void Unlink(LevelScenes scenes, ICall call)
        {
            double actor = call.Number(1);
            if (call.Count > 1 && Cast.IsActor((int)actor))
            {
                scenes.Unlink(call.Text(0), (int)actor);
            }
        }
    }
}
