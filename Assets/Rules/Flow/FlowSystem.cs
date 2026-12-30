using System;
using System.Collections.Generic;
using System.Globalization;
using Overdue.Asking;
using Overdue.Dialogs;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Pictures;
using Overdue.Saves;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Flow
{
    /// <summary>Which level is played and with which story.</summary>
    public sealed class FlowSystem : IFlow
    {
        // Its dialogs show the menu.
        private const string FIRST_MAP = "black";

        // The line of the console for a way into a map, and how one goes on that is between scenes.
        private const string LINE = MapWords.COMMAND + " ";
        private const string BETWEEN_SCENES = " " + MapWords.BETWEEN_SCENES;

        // The state from which every game begins, and the entry that makes a game of it, by the difficulty.
        private const int NEW_GAME = 999;
        private const string NEW_GAME_ENTRY = "4:{0:0000}";

        // The entry of the dialogs with this number forgets the title of the last map; those of the maps set theirs.
        private const string TITLE_ENTRY = "900:{0}";
        private const int NO_TITLE = 0;

        private readonly IRequests requests;
        private readonly NextJourney next;
        private readonly MapNumbers mapNumbers;
        private readonly SaveReader saveReader;
        private readonly SaveWriter saveWriter;
        private readonly PhotographFiles photographFiles;
        private readonly SaveRule saveRule;
        private readonly StorySaver storySaver;
        private readonly StoryKeys storyKeys;
        private readonly SeenList seenList;
        private readonly SceneKeeper sceneKeeper;
        private readonly SceneWatch watch;

        // Writes all files of this part, so what is asked for first is there first.
        private readonly WorkBehind behind;

        // Those that the player is in; null between two levels.
        private Story story;
        private Level level;

        // The save with which the player is on his way, until its level is there; null for none.
        private FoundSave arriving;

        /// <param name="files">Asked for the saves that came with the game, or were made with it.</param>
        /// <param name="texts">Asked for the table of the maps that the dialogs know a name for.</param>
        /// <param name="maps">Asked which maps there are.</param>
        /// <param name="saves">Reads and writes what is in a save file.</param>
        /// <param name="pictures">Reads and writes the pictures of the photographs beside it.</param>
        /// <param name="settings">
        /// Asked for the user, where he may save, and whether the dialogs have named a place to save by itself.
        /// </param>
        /// <param name="keys">Get what a save says of them.</param>
        /// <param name="console">Asked to keep back the lines behind a change of the level.</param>
        /// <param name="commands">The console's, to which this part adds its own.</param>
        /// <param name="requests">Asked to run entries of the dialogs.</param>
        /// <param name="machine">Asked to end the program.</param>
        /// <param name="holds">Asked who has the leader.</param>
        /// <param name="now">The clock on the wall, in UTC.</param>
        /// <param name="folder">Where the program writes. It need not be there yet.</param>
        /// <param name="dialogs">Asked which scenes follow each other.</param>
        /// <param name="choices">What the player has chosen in the start menu.</param>
        /// <param name="log">Takes a line for whoever looks for a mistake.</param>
        public FlowSystem(
            IGameFiles files, IGameTexts texts, IMaps maps, ISaves saves, IPictures pictures, ISettings settings,
            IKeys keys, IConsole console, ICommands commands, IRequests requests, IMachine machine, Holds holds,
            Clock clock, Func<DateTime> now, string folder, IDialogs dialogs, Choices choices, Action<string> log)
        {
            this.requests = requests;
            var ownFiles = new OwnFiles(folder, log);
            behind = new WorkBehind(log);
            next = new NextJourney(maps, line => storySaver.SetOut(line, story, level), log);
            mapNumbers = new MapNumbers(texts);
            saveReader = new SaveReader(files, ownFiles, saves, settings, log);
            photographFiles = new PhotographFiles(files, ownFiles, pictures, log);
            saveWriter = new SaveWriter(ownFiles, photographFiles, saves, settings, choices, behind, log);
            saveRule = new SaveRule(settings, holds);
            storySaver = new StorySaver(saveWriter, settings, now);
            storyKeys = new StoryKeys(keys);
            seenList = new SeenList(files, ownFiles, log);
            sceneKeeper = new SceneKeeper(ownFiles, saves, seenList, behind);
            watch = new SceneWatch(console, holds, clock, new SceneChain(dialogs), choices);
            new FlowLines(this, next, console, machine, log).AddTo(commands);
        }

        public void Start() => next.AskForMap(LINE + FIRST_MAP, FIRST_MAP, null, false);

        public void Go(string mapName, string start) =>
            next.AskForMap(LINE + mapName, mapName, start, false);

        public bool BeginNewGame(Difficulty difficulty) => Load(
            SavePath.NameOf(SavePath.GAMES_OWN, NEW_GAME),
            string.Format(CultureInfo.InvariantCulture, NEW_GAME_ENTRY, (int)difficulty));

        public bool Load(string save, string entry = null) => AskForSave(save, entry, null);

        public IReadOnlyList<SeenScene> SeenScenes()
        {
            AwaitFiles();
            return seenList.Read();
        }

        public bool Watch(SeenScene scene) =>
            AskForSave(SavePath.NameOf(SavePath.GAMES_OWN, scene.Number), null, scene);

        public Journey Take()
        {
            Journey journey = next.Take(out FoundSave save, out SeenScene watched);
            if (journey == null)
            {
                return null;
            }

            arriving = save;
            if (journey.Save != null)
            {
                storySaver.BeginAnew();
                if (!journey.IsNew)
                {
                    storyKeys.TakeFrom(journey.Save);
                }
            }

            watch.Travel(journey, watched);
            return journey;
        }

        public void Announce(string mapName)
        {
            RunTitleEntry(NO_TITLE);
            if (mapNumbers.TryFind(mapName, out int number))
            {
                RunTitleEntry(number);
            }
        }

        public void Enter(Story story, Level level)
        {
            this.story = story;
            this.level = level;
            if (arriving != null)
            {
                // It can have been saved over since it was read.
                AwaitFiles();
                photographFiles.Read(arriving, story.Photographs);
                arriving = null;
            }

            watch.Enter(story);
        }

        public void Frame()
        {
            if (level != null && watch.Frame(story, next.IsAsked))
            {
                next.AskForMap(LINE + FIRST_MAP + BETWEEN_SCENES, FIRST_MAP, null, true);
            }
        }

        public void Leave()
        {
            story = null;
            level = null;
        }

        public void AwaitFiles() => behind.Wait();

        public void Note(int number, string title, string script)
        {
            if (level != null && !watch.IsOn && SeenList.CanHave(number))
            {
                sceneKeeper.Keep(story, level, new SeenScene(number, title, script));
            }
        }

        public SaveHindrance WhyNotSave() => level == null ? SaveHindrance.NoGame : saveRule.WhyNot(story.Variables);

        public ISaveOnItsWay Save(int slot, byte[] picture = null) => saveWriter.Write(story, level, slot, picture);

        /// <param name="watched">The scene for which it is loaded; null for a game that goes on.</param>
        private bool AskForSave(string name, string entry, SeenScene watched)
        {
            // It can be one that is being written.
            AwaitFiles();
            FoundSave save = saveReader.Read(name);
            return save != null && next.AskForSave(save, entry, watched);
        }

        private void RunTitleEntry(int number) =>
            requests.RunEntry(string.Format(CultureInfo.InvariantCulture, TITLE_ENTRY, number));
    }
}
