using System;
using System.Linq;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>The commands by which dialogs and the console ask for scripts.</summary>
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

        private readonly IRequests requests;

        public SceneLines(IRequests requests)
        {
            this.requests = requests;
        }

        public void AddToDialogs(LevelTable dialogs)
        {
            dialogs.Add("playscene", (scenes, call) => scenes.Play(OrderIn(scenes, call, false, false)));
            dialogs.Add("loopscene", (scenes, call) => scenes.Play(OrderIn(scenes, call, false, true)));
            dialogs.Add("playambient", (scenes, call) => scenes.Play(OrderIn(scenes, call, true, false)));
            dialogs.Add("loopambient", (scenes, call) => scenes.Play(OrderIn(scenes, call, true, true)));
            dialogs.Add("stopscene", (scenes, call) => Stop(scenes, call.Text(0), false));
            dialogs.Add("stopambient", (scenes, call) => Stop(scenes, call.Text(0), true));
            dialogs.Add("chainscripts", Chain);
            dialogs.Add("UnlinkEntity", Unlink);
        }

        public void AddToConsole(LevelTable console)
        {
            console.Add("ui_playscene",
                (scenes, call) => scenes.Play(new SceneOrder(call.Text(SCRIPT)) { GlidesBack = true }));
            console.Add("ui_chainscripts", Chain);
        }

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
