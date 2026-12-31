using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Flow;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Saves;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Play
{
    /// <summary>
    /// The whole game, without Unity. It lives as long as the program, holds the story and the level, makes and drops
    /// both, and says what happens in a frame and in which order. App asks it once a frame.
    /// </summary>
    public sealed class Game
    {
        private readonly Parts parts;
        private readonly PictureTurn picture;
        private readonly KeyDesk keys;
        private readonly LevelTurn turn;
        private readonly ScreenTurn screens;
        private readonly PauseTurn pause;

        // What is seen while a level is on its way.
        private readonly IWaitPicture wait;

        // What lies over the picture in this frame.
        private readonly List<Cutout> cutouts = new List<Cutout>();

        // What lay over the level as it went on last. It stays in a pause.
        private readonly List<Cutout> overLevel = new List<Cutout>();

        // The class of the one who is walked through the levels as long as the story has nobody in its party.
        private string leaderClass;

        // The level on its way; null when none is.
        private ComingLevel coming;

        /// <param name="view">Null as long as nothing draws a level.</param>
        /// <param name="over">Null as long as nothing draws what lies over the level.</param>
        /// <param name="output">Null as long as nobody listens.</param>
        public Game(Parts parts, ILevelView view, IInterfaceView over = null, ISoundOutput output = null)
        {
            this.parts = parts;
            picture = new PictureTurn(
                Shown, new Brightness(parts.Settings, parts.ConsoleCommands), view, over);
            turn = new LevelTurn(this, parts, parts.Choices, output);
            pause = new PauseTurn(
                new Pause(turn.Painter, parts.ConsoleCommands, () => screens.HasMenu, turn.Machine.Quit), Holds,
                () => screens.HasMenu);
            keys = new KeyDesk(parts.Keys, Holds, turn.Press, () => screens.Open, pause);
            Saves = new SaveFiles(
                parts.Kinds, parts.ModelLights, parts.Weathers, parts.Spaces, turn.Animations, parts.Keys, parts.Texts,
                parts.Party.Records, parts.Magic.Bugs, parts.Magic.Devices, parts.Files.Folder);
            Flow = new FlowSystem(
                parts.Files, parts.Texts, parts.Maps, Saves, parts.PictureFiles, parts.Settings, parts.Keys,
                parts.Console, parts.ConsoleCommands, turn.Requests, turn.Machine, Holds, Clock,
                () => DateTime.UtcNow, parts.SaveFolder, turn.Dialogs, parts.Choices, parts.Log);
            SavedGames = new SavedGames(
                parts.Files, Saves, parts.PictureFiles, parts.Settings, parts.SaveFolder, parts.Log);
            wait = new WaitPicture(turn.Painter, parts.Texts, Clock);
            screens = new ScreenTurn(this, parts, turn);
            WeatherLines.Add(parts.ConsoleCommands, parts.Weathers, () => Level);
            TimeLines.Add(parts.ConsoleCommands, Clock);
            Shown.Cutouts = cutouts;
        }

        public Clock Clock { get; } = new Clock();

        public Holds Holds { get; } = new Holds();

        /// <summary>Where everybody looks from who can have the view.</summary>
        public Views Views { get; } = new Views();

        public Pointer Pointer { get; } = new Pointer();

        /// <summary>What shows in the level where the pointer is.</summary>
        public FloatingPointer FloatingPointer { get; } = new FloatingPointer();

        public Shown Shown { get; } = new Shown();

        /// <summary>What is heard, for the side of Unity.</summary>
        public Heard Heard { get; } = new Heard();

        /// <summary>The game's save files.</summary>
        public ISaves Saves { get; }

        /// <summary>Which level is played with which story: new games, saved ones, and ways between maps.</summary>
        public IFlow Flow { get; }

        /// <summary>What the user has saved, for the menu.</summary>
        public ISavedGames SavedGames { get; }

        /// <summary>What lasts from level to level; null before one begins.</summary>
        public Story Story { get; private set; }

        /// <summary>The level being played; null when none is, or while one is being loaded.</summary>
        public Level Level { get; private set; }

        public bool IsLoading => coming != null;

        /// <summary>Whether all stands still for a pause: what moves, what is heard, and what can be clicked.</summary>
        public bool IsStill => pause.IsStill;

        /// <summary>
        /// Whether there is no pointer now: the mouse only turns the view of the leader, or a level is on its way.
        /// </summary>
        public bool IsPointerAway => IsLoading || turn.IsMouseTurning;

        /// <summary>
        /// Where the game wants the pointer, on the screen of 640 by 480; null when it stays. App asks after each frame.
        /// </summary>
        public Vector2? TakePointerMove() => turn.Machine.TakePointerMove();

        /// <summary>Whether the player has ended the program. App looks after each frame.</summary>
        public bool IsOver => turn.Machine.IsOver;

        /// <summary>Begins as the program does for the player: with what is shown before the menu, and then that.</summary>
        public void Start()
        {
            Begin(new Story());
            Flow.Start();
        }

        /// <summary>Begins a new game with a story just made. What was played before is dropped.</summary>
        public void Begin(Story story)
        {
            Leave(isStoryOver: true);
            Story = story;
            screens.Begin(story);
            turn.Begin(story);
        }

        /// <summary>Goes on with a save. What was played before is dropped. Its level is there some frames later.</summary>
        /// <param name="entry">The entry of the dialogs that runs when it is there; null for none.</param>
        public void Continue(ISave save, string entry = null)
        {
            TakeUp(save);
            string mapName = Entering.NameOf(parts, save.MapName, Story);
            Enter(() => Entering.Make(parts, save, mapName), isNew: false, entry);
        }

        // The story of a save goes on. What was played before is dropped.
        private void TakeUp(ISave save)
        {
            Leave(isStoryOver: true);
            Story = save.Story();
            foreach (Member member in Story.Party.Everybody)
            {
                // The figures of a save are those of the moment, but what they go by may have changed since.
                parts.Party.Members.WorkOut(member);
            }

            screens.Begin(Story);
            turn.TakeUp(Story);
            leaderClass = null;
        }

        /// <summary>Whether a condition of a model's look is met now, by the numbers of the story.</summary>
        public bool IsMet(string condition) => parts.Conditions.IsMet(condition, turn.Number);

        /// <summary>
        /// Leaves the level and goes to a map as nobody has been in it yet, but for what is gone from it in the story.
        /// It is there some frames later.
        /// </summary>
        /// <param name="leader">
        /// The class of the one who is walked there, when the story has nobody in its party; null for nobody.
        /// </param>
        /// <param name="start">The name of the start where he comes in; null for the map's usual one.</param>
        /// <param name="isBetweenScenes">See <see cref="Journey.IsBetweenScenes"/>.</param>
        public void EnterMap(
            string mapName, string leader = null, string start = null, bool isBetweenScenes = false)
        {
            // First, as only then the story has its one party again.
            Leave();
            turn.GiveUpSavedLevel();
            mapName = Entering.NameOf(parts, mapName, Story);
            if (Story != null)
            {
                Flow.Announce(mapName);
            }

            leaderClass = Story?.Party.Leader is Member leads ? "character_" + leads.Name.ToLowerInvariant() : leader;
            var arrival = new Arrival
            {
                Gone = Story?.Gone, Leader = leaderClass,
                Entrance = parts.Choices.MendsBlockedWays ? LostStart.Mended(mapName, start) : start,
                Variable = turn.Number,
            };
            Enter(() => Entering.Make(parts, mapName, arrival), isBetweenScenes: isBetweenScenes);
        }

        /// <summary>Leaves the level and goes to another, which is there some frames later.</summary>
        /// <param name="make">
        /// Makes the level's record, on another thread. Nothing else runs meanwhile, so it can read the story.
        /// </param>
        /// <param name="isNew">Whether nobody has been in it yet. False for one of a save.</param>
        /// <param name="entry">The entry of the dialogs that runs last, when it is there; null for the map's.</param>
        /// <param name="isBetweenScenes">See <see cref="Journey.IsBetweenScenes"/>.</param>
        public void Enter(Func<Level> make, bool isNew = true, string entry = null, bool isBetweenScenes = false)
        {
            Leave();
            wait.Begin(Story, isBetweenScenes);
            coming = new ComingLevel(
                () =>
                {
                    Level level = make();
                    turn.Ahead(level);
                    return level;
                },
                isNew, entry);
        }

        /// <summary>Leaves the level, or the one on its way. All that was kept about it is dropped at once.</summary>
        public void Leave() => Leave(isStoryOver: false);

        private void Leave(bool isStoryOver)
        {
            pause.End();
            if (Level == null && !IsLoading)
            {
                return;
            }

            turn.Close(isStoryOver);
            Level = null;
            coming = null;
            Flow.Leave();
            turn.Leave();
            cutouts.Clear();
            overLevel.Clear();
            Holds.Clear();
            picture.Leave();
            parts.EndLevel();
        }

        /// <summary>One frame.</summary>
        public void Frame(FrameInput input)
        {
            Clock.Advance(input.Seconds, IsStill || Holds.Of(Things.Time) != Holder.Walking, isBattleStill: false);
            Pointer.Place = input.PointerPlace;
            Pointer.Step = input.MouseStep;
            Pointer.Buttons = pause.Left(input.MouseButtons);
            if (!IsStill)
            {
                turn.Point();
            }

            bool wasLoading = IsLoading;
            if (wasLoading)
            {
                keys.Keep(input.Keys);
                Load();
            }
            else
            {
                GoOn(input);
            }

            if (IsLoading)
            {
                cutouts.Clear();
                wait.Paint(cutouts);
            }

            // In the frame in which a level comes in nobody has looked at it yet, so what was seen before stays.
            bool isSeen = !wasLoading || IsLoading;
            if (isSeen)
            {
                Shown.Soon = parts.TakeSoon();
                picture.Show(Clock.Share);
                picture.Develop(turn.Machine);
            }

            turn.Hear(isSeen);
        }

        // One frame while nothing is being loaded.
        private void GoOn(FrameInput input)
        {
            keys.Pass(input);
            Pointer.Buttons = pause.Left(input.MouseButtons);
            if (!IsStill)
            {
                turn.Skip(keys.IsDown(SceneSkip.KEY), input.Seconds);
            }

            parts.Console.Run();
            screens.Frame(IsStill);
            if (Travel() || Level == null || (!IsStill && !PlayOn()))
            {
                return;
            }

            Shown.Pointer = FloatingPointer;
            cutouts.Clear();
            if (screens.Open != null)
            {
                screens.Paint(cutouts);
            }
            else
            {
                cutouts.AddRange(overLevel);
            }

            pause.Paint(cutouts);
        }

        // One frame of the level. Says whether it is still there afterwards.
        private bool PlayOn()
        {
            if (Clock.IsTick)
            {
                Level.Ticks++;
                Level.Lights.Step = Level.Ticks;
                turn.Tick();
            }

            turn.Frame();
            Flow.Frame();
            turn.Look(picture);
            if (Travel())
            {
                return false;
            }

            if (screens.Open == null)
            {
                turn.Tell();
                overLevel.Clear();
                turn.Paint(overLevel);
            }

            return true;
        }

        // Goes where somebody has asked to go. Whoever asks is in the middle of his work in the level, so it is left only
        // when nobody is at work any more.
        private bool Travel()
        {
            Journey journey = Flow.Take();
            if (journey == null)
            {
                return false;
            }

            if (journey.Save != null && !journey.IsNew)
            {
                Continue(journey.Save, journey.Entry);
            }
            else
            {
                if (journey.Save != null)
                {
                    TakeUp(journey.Save);
                    turn.EndSplit(Story);
                }

                EnterMap(journey.MapName, leaderClass, journey.Start, journey.IsBetweenScenes);
            }

            return true;
        }

        private void Load()
        {
            if (!coming.IsDone)
            {
                return;
            }

            ComingLevel done = coming;
            if (done.HasFailed)
            {
                Leave();
            }

            // Throws what went wrong. There is no level then, and the program goes on.
            Level made = done.Level;
            if (turn.IsRead(made) && picture.Prepare(made))
            {
                coming = null;
                Level = made;
                string firstEntry = turn.Enter(made, Story, done.IsNew);
                if (Story != null)
                {
                    Flow.Enter(Story, made);
                }

                turn.Run(firstEntry ?? done.Entry);
            }
        }
    }
}
