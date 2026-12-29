using System;
using Overdue.Animations;
using Overdue.Asking;
using Overdue.Cutscenes;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>
    /// Plays the game's scripts, and shows what somebody has in his hand. All that belongs to a level is in
    /// <see cref="LevelScenes"/>; this has the one that is played, and hands on what is asked.
    /// </summary>
    public sealed class ScenePlayer : IScenes, IHands
    {
        private readonly Surroundings around;
        private readonly Veil veil;
        private readonly Letterbox letterbox;

        // Null while there is no level.
        private LevelScenes scenes;

        /// <summary>Adds the commands of this part to both tables.</summary>
        /// <param name="console">The commands of the console.</param>
        /// <param name="dialogs">The commands of dialogs.</param>
        /// <param name="effects">The parts that are asked for what one hears and sees for a moment.</param>
        /// <param name="log">Gets a line for each trouble, and not the same one twice.</param>
        /// <param name="choices">The player's; null for those at the start.</param>
        public ScenePlayer(
            ICutscenes cutscenes, IGameFiles files, ILevels levels, IAnimations animations, Clock clock, Holds holds,
            Views views, ILens lens, IRequests requests, ICommands console, ICommands dialogs, EffectParts effects,
            Action<string> log, Choices choices = null)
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
                Effects = effects,
                Console = console,
                Log = logOnce,
                Choices = choices ?? new Choices(),
            };
            veil = new Veil(clock);
            letterbox = new Letterbox(clock);
            var lines = new SceneLines(requests);
            var ofDialogs = new LevelTable(dialogs, () => scenes);
            lines.AddToDialogs(ofDialogs);
            lines.AddToConsole(new LevelTable(console, () => scenes));
            new EffectLines(cutscenes).AddTo(ofDialogs);
        }

        public Action<ICutscene, string> Beginning { get; set; }

        public Action GlidingBack
        {
            get => around.GlidingBack;
            set => around.GlidingBack = value;
        }

        public bool CanSkip => scenes != null && scenes.CanSkip;

        public ISceneFight Fight
        {
            get => around.Fight;
            set => around.Fight = value;
        }

        public void BeginStory() => letterbox.Clear();

        public void Enter(Level level, IMoversRun movers, ILeaderViewRun view)
        {
            Leave();
            scenes = new LevelScenes(
                around, level, movers, view, veil, letterbox, (script, name) => Beginning?.Invoke(script, name));
            scenes.Begin();
        }

        public void Leave()
        {
            scenes?.Leave();
            scenes = null;
        }

        public IScene Play(SceneOrder order) => scenes?.Play(order);

        public void StopAll() => scenes?.StopAll(run => !run.Order.IsAmbient);

        public void Tick() => scenes?.Tick();

        public void Frame() => scenes?.Frame();

        public void Show(Shown shown) => scenes?.Effects.Show(shown);

        public void Skip() => scenes?.Skip();

        public void Hold(Entity thing, string ownSpot, Entity holder, string spot) =>
            scenes?.Effects.Hands.Hold(thing, ownSpot, holder, spot);
    }
}
