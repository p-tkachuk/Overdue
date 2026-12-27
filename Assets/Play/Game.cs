using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Animations;
using Overdue.Cutscenes;
using Overdue.Flow;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Particles;
using Overdue.Saves;
using Overdue.Scenes;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Sounds;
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
        private readonly LeaderTurn leader;
        private readonly IAnimations animations;
        private readonly SoundTurn sounds;
        private readonly DialogTurn dialogs;
        private readonly PeopleTurn people;
        private readonly TalkTurn talks;
        private readonly SkillTurn skills;
        private readonly IParticles particles;
        private readonly IScenes scenes;
        private readonly StoryTurn records;
        private readonly Machine machine;

        // What lies over the level in this frame.
        private readonly List<Cutout> cutouts = new List<Cutout>();

        // Which frame everybody shows; null while there is no level.
        private IAnimationsRun animating;

        // The class of the one who is walked through the levels as long as the story has nobody in its party.
        private string leaderClass;

        // The level on its way; null when none is.
        private ComingLevel coming;

        /// <param name="view">Null as long as nothing draws a level.</param>
        /// <param name="choices">The player's; null for those at the start.</param>
        /// <param name="over">Null as long as nothing draws what lies over the level.</param>
        /// <param name="output">Null as long as nobody listens.</param>
        public Game(
            Parts parts, ILevelView view, Choices choices = null, IInterfaceView over = null, ISoundOutput output = null)
        {
            this.parts = parts;
            picture = new PictureTurn(Shown, parts.Settings, view, over);
            keys = new KeyDesk(parts.Keys, key => dialogs.Press(key));
            choices ??= new Choices();
            var requests = new Requests(
                parts.Console, parts.Log, (map, start) => Flow.Go(map, start), speed => leader.Throw(speed),
                entry => dialogs.Run(entry), (with, entry) => dialogs.Talk(with, entry),
                thing => skills.PickUp(thing));
            sounds = new SoundTurn(parts, Clock, Holds, Heard, () => Level, output);
            machine = new Machine(sounds.Sounds, Pointer);
            particles = new ParticleMaker(
                parts.Files, parts.Texts, parts.Models, parts.ModelFiles, parts.Pictures, Clock, parts.Dice, parts.Log);
            people = new PeopleTurn(
                parts, requests, machine, particles, Shown, Clock, Holds, choices);
            var leaderView = new LeaderView(Clock, Holds, Views, Pointer, parts.Settings, parts.ConsoleCommands);
            talks = new TalkTurn(parts, people.Talks, Clock, Holds, Views, Pointer, leaderView.Lens);
            dialogs = new DialogTurn(parts, machine, Clock, Holds, Pointer, choices, talks);
            skills = new SkillTurn(parts, dialogs, machine, Clock, Holds);
            leader = new LeaderTurn(
                new LeaderWalk(Clock, Holds, parts.Keys, parts.Settings, parts.ConsoleCommands, () => Level),
                leaderView,
                new LeaderAhead(
                    Clock, Holds, Views, Pointer, FloatingPointer, parts.Keys, parts.Settings, parts.ConsoleCommands,
                    requests));
            animations = new SequencePlayer(
                parts.Models, parts.ModelFiles, parts.Texts, Clock, choices);
            scenes = new ScenePlayer(
                new CutsceneSystem(), parts.Files, parts.Levels, animations, Clock, Holds, Views, leaderView.Lens, requests,
                parts.ConsoleCommands, parts.DialogCommands, SceneEffects.Of(parts, sounds, particles),
                parts.Log);
            records = new StoryTurn(parts, requests, () => Level);
            Saves = new SaveFiles(
                parts.Kinds, parts.ModelLights, parts.Weathers, parts.Spaces, animations, parts.Keys, parts.Texts,
                parts.Party.Records, parts.Magic.Bugs, parts.Magic.Devices);
            Flow = new FlowSystem(
                parts.Files, parts.Texts, parts.Maps, Saves, parts.Settings, parts.Keys, parts.Console,
                parts.ConsoleCommands, requests, machine, Holds, Clock, parts.OwnFolder, parts.Log);
            scenes.Beginning = (script, name) => Flow.Note(script.Id, script.Title, name);
            WeatherLines.Add(parts.ConsoleCommands, parts.Weathers, () => Level);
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

        /// <summary>What lasts from level to level; null before one begins.</summary>
        public Story Story { get; private set; }

        /// <summary>The level being played; null when none is, or while one is being loaded.</summary>
        public Level Level { get; private set; }

        public bool IsLoading => coming != null;

        /// <summary>Whether there is no pointer now, as the mouse only turns the view of the leader.</summary>
        public bool IsPointerAway => Holds.Of(Things.Pointer) == Holder.Walking && leader.TurnsWithTheMouse;

        /// <summary>
        /// Where the game wants the pointer, on the screen of 640 by 480; null when it stays. App asks after each frame.
        /// </summary>
        public Vector2? TakePointerMove() => machine.TakePointerMove();

        /// <summary>Begins a new game with a story just made. What was played before is dropped.</summary>
        public void Begin(Story story)
        {
            Leave(isStoryOver: true);
            Story = story;
            records.Begin(story);
            dialogs.Begin(story);
        }

        /// <summary>Goes on with a save. What was played before is dropped. Its level is there some frames later.</summary>
        /// <param name="entry">The entry of the dialogs that runs when it is there; null for none.</param>
        public void Continue(ISave save, string entry = null)
        {
            Leave(isStoryOver: true);
            Story = save.Story();
            foreach (Member member in Story.Party.Everybody)
            {
                // The figures of a save are those of the moment, but what they go by may have changed since.
                parts.Party.Members.WorkOut(member);
            }

            records.Begin(Story);
            dialogs.TakeUp(Story);
            leaderClass = null;
            Enter(() => Entering.Make(parts, save), isNew: false, entry);
        }

        /// <summary>
        /// Leaves the level and goes to a map as nobody has been in it yet, but for what is gone from it in the story.
        /// It is there some frames later.
        /// </summary>
        /// <param name="leader">
        /// The class of the one who is walked there, when the story has nobody in its party; null for nobody.
        /// </param>
        /// <param name="start">The name of the start where he comes in; null for the map's usual one.</param>
        public void EnterMap(string mapName, string leader = null, string start = null)
        {
            // First, as only then the story has its one party again.
            Leave();
            dialogs.GiveUpSavedLevel();
            if (Story != null)
            {
                Flow.Announce(mapName);
            }

            leaderClass = Story?.Party.Leader is Member leads ? "character_" + leads.Name.ToLowerInvariant() : leader;
            var arrival = new Arrival
            {
                Gone = Story?.Gone, Leader = leaderClass, Entrance = start, Variable = dialogs.Number,
            };
            Enter(() => Entering.Make(parts, mapName, arrival));
        }

        /// <summary>Leaves the level and goes to another, which is there some frames later.</summary>
        /// <param name="make">
        /// Makes the level's record, on another thread. Nothing else runs meanwhile, so it can read the story.
        /// </param>
        /// <param name="isNew">Whether nobody has been in it yet. False for one of a save.</param>
        /// <param name="entry">The entry of the dialogs that runs last, when it is there; null for the map's.</param>
        public void Enter(Func<Level> make, bool isNew = true, string entry = null)
        {
            Leave();
            coming = new ComingLevel(
                () =>
                {
                    Level level = make();
                    sounds.Sounds.Ahead(level);
                    particles.Ahead(level);
                    return level;
                },
                isNew, entry);
        }

        /// <summary>Leaves the level, or the one on its way. All that was kept about it is dropped at once.</summary>
        public void Leave() => Leave(isStoryOver: false);

        private void Leave(bool isStoryOver)
        {
            if (Level == null && !IsLoading)
            {
                return;
            }

            // First, as a window that closes can still ask for something in the level.
            dialogs.Leave(isStoryOver);
            skills.Leave();
            talks.Leave();
            people.Leave();
            scenes.Leave();
            Level = null;
            coming = null;
            Flow.Leave();
            leader.Leave();
            sounds.Leave();
            particles.Leave();
            cutouts.Clear();
            animating = null;
            Holds.Clear();
            picture.Leave();
            parts.EndLevel();
        }

        /// <summary>One frame.</summary>
        public void Frame(FrameInput input)
        {
            Clock.Advance(input.Seconds, Holds.Of(Things.Time) != Holder.Walking, isBattleStill: false);
            Pointer.Place = input.PointerPlace;
            Pointer.Step = input.MouseStep;
            Pointer.Buttons = input.MouseButtons;
            dialogs.Point();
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

            // In the frame in which a level comes in nobody has looked at it yet, so what was seen before stays.
            if (!wasLoading || IsLoading)
            {
                picture.Show(Clock.Share);
            }

            // Last, as it is heard from where the picture is seen from. Music goes on without a level too.
            sounds.Frame(Shown.Eye);
        }

        // One frame while nothing is being loaded.
        private void GoOn(FrameInput input)
        {
            // A menu and a tool read the keys themselves while they have them.
            keys.Pass(input.Keys, areTheGames: Holds.Of(Things.Keys) < Holder.Menu);
            parts.Console.Run();
            if (Travel() || Level == null)
            {
                return;
            }

            if (Clock.IsTick)
            {
                Tick();
            }

            // What goes by frames follows here: orders, dialogs, the view of a talk, leader, scenes, battle, the choice
            // of the view, animations, effects.
            people.Frame();
            dialogs.Frame(leader.PointedAt);
            records.Frame();
            talks.Frame();
            skills.Frame();
            leader.Frame();
            scenes.Frame();
            Flow.Frame();
            picture.Choose(Holds.Of(Things.View), Views, leader);
            animating.Frame();
            sounds.MoveFaces();
            Shown.Patches.Clear();
            scenes.Show(Shown);
            particles.Frame(Shown.Eye, Shown.Patches);
            if (Level.Weather != null)
            {
                parts.Weathers.Advance(Level.Weather, Clock.Seconds);
            }

            if (Travel())
            {
                return;
            }

            Shown.Pointer = FloatingPointer;
            cutouts.Clear();
            dialogs.Paint(cutouts);
            skills.Paint(cutouts);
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

            if (journey.Save != null)
            {
                Continue(journey.Save, journey.Entry);
            }
            else
            {
                EnterMap(journey.MapName, leaderClass, journey.Start);
            }

            return true;
        }

        // One tick: all that moves in the level, and then the scenes.
        private void Tick()
        {
            Level.Ticks++;
            Level.Lights.Step = Level.Ticks;
            people.Tick();
            skills.Tick();
            scenes.Tick();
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
            if (parts.IsReady && picture.Prepare(made))
            {
                coming = null;
                Level = made;
                // What the level before has left for the console is done before the parts enter this one, which they do
                // here, in the order of the design's table, but after its dialogs are there. Its own first entry comes
                // when everybody is in it.
                string firstEntry = dialogs.Enter(made);
                parts.Console.Run();
                people.Enter(made);
                leader.Enter(made, people);
                talks.Enter(made, leader);
                animating = animations.Enter(made);
                sounds.Enter(made, animating);
                particles.Enter(made);
                scenes.Enter(made, people.Moving, leader.View);
                people.BringIn(Story, done.IsNew, leader);
                skills.Enter(made, Story, people, leader);
                if (Story != null)
                {
                    Flow.Enter(Story, made);
                }

                firstEntry ??= done.Entry;
                if (firstEntry != null)
                {
                    dialogs.Run(firstEntry);
                }
            }
        }
    }
}
