using System;
using Overdue.Animations;
using Overdue.Asking;
using Overdue.Cutscenes;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>
    /// Plays the game's scripts. All that belongs to a level is in <see cref="LevelScenes"/>; this has the one that is
    /// played, and hands on what is asked.
    /// </summary>
    public sealed class ScenePlayer : IScenes
    {
        private readonly Surroundings around;

        // Null while there is no level.
        private LevelScenes scenes;

        /// <summary>Adds the commands of this part to both tables.</summary>
        /// <param name="console">The commands of the console.</param>
        /// <param name="dialogs">The commands of dialogs.</param>
        /// <param name="log">Gets a line for each trouble, and not the same one twice.</param>
        public ScenePlayer(
            ICutscenes cutscenes, IGameFiles files, ILevels levels, IAnimations animations, Clock clock, Holds holds,
            Views views, ILens lens, IRequests requests, ICommands console, ICommands dialogs, Action<string> log)
        {
            var logOnce = new LogOnce(log);
            around = new Surroundings
            {
                Cutscenes = cutscenes,
                Files = new ScriptFiles(files, cutscenes, logOnce),
                Levels = levels,
                Animations = animations,
                Clock = clock,
                Holds = holds,
                Views = views,
                Lens = lens,
                Requests = requests,
                Console = console,
                Log = logOnce,
            };
            var lines = new SceneLines(() => scenes, requests);
            lines.AddToDialogs(dialogs);
            lines.AddToConsole(console);
        }

        public Action<ICutscene, string> Beginning { get; set; }

        public bool CanSkip => scenes != null && scenes.CanSkip;

        public void Enter(Level level, IMoversRun movers, ILeaderViewRun view)
        {
            Leave();
            scenes = new LevelScenes(
                around, level, movers, view, (script, name) => Beginning?.Invoke(script, name));
            scenes.BeginAmbient();
        }

        public void Leave()
        {
            scenes?.Leave();
            scenes = null;
        }

        public IScene Play(SceneOrder order) => scenes?.Play(order);

        public void Tick() => scenes?.Tick();

        public void Frame() => scenes?.Frame();

        public void Skip() => scenes?.Skip();
    }
}
