using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Overdue.Animations;
using Overdue.Cutscenes;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Orders;
using Overdue.Particles;
using Overdue.Saves;
using Overdue.Scenes;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Sounds;
using Overdue.Stories;
using Overdue.Timing;
using Overdue.Walks;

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
        private readonly IMovers movers;
        private readonly SoundTurn sounds;
        private readonly DialogTurn dialogs;
        private readonly IWalks walks;
        private readonly IParticles particles;
        private readonly IScenes scenes;
        private readonly IOrders orders;
        private readonly StoryTurn records;

        // What lies over the level in this frame.
        private readonly List<Cutout> cutouts = new List<Cutout>();

        // What moves by itself; null while there is no level.
        private IMoversRun moving;

        // Who walks by ticks; null while there is no level.
        private IWalksRun walking;

        // Which frame everybody shows; null while there is no level.
        private IAnimationsRun animating;

        // What the dialogs have told somebody to do; null while there is no level.
        private IOrdersRun ordering;

        // Where somebody in the level has asked to go in this frame, and to which start there; null for nowhere.
        private string nextMap, nextStart;

        // The class of the one who is walked through the levels as long as the story has nobody in its party.
        private string leaderClass;

        // Whether the level, or the one on its way, was just made from its map. False for one of a save.
        private bool isNew;

        // The level on its way; null when none is.
        private Task<Level> loading;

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
                parts.Console, parts.Log, Go, speed => leader.Throw(speed), entry => dialogs.Run(entry));
            sounds = new SoundTurn(parts, Clock, Heard, () => Level, output);
            dialogs = new DialogTurn(parts, Clock, Holds, Pointer, choices);
            movers = new MoverSystem(requests, new Machine(sounds.Sounds), choices);
            walks = new Walkers(parts.Dice, requests, Holds);
            var leaderView = new LeaderView(Clock, Holds, Views, Pointer, parts.Settings, parts.ConsoleCommands);
            leader = new LeaderTurn(
                new LeaderWalk(Clock, Holds, parts.Keys, parts.Settings, parts.ConsoleCommands, () => Level),
                leaderView,
                new LeaderAhead(
                    Clock, Holds, Views, Pointer, FloatingPointer, parts.Keys, parts.Settings, parts.ConsoleCommands,
                    requests));
            animations = new SequencePlayer(
                parts.Models, parts.ModelFiles, parts.Texts, Clock, choices);
            particles = new ParticleMaker(
                parts.Files, parts.Texts, parts.Models, parts.ModelFiles, parts.Pictures, Clock, parts.Dice, parts.Log);
            scenes = new ScenePlayer(
                new CutsceneSystem(), parts.Files, parts.Levels, animations, Clock, Holds, Views, leaderView.Lens, requests,
                parts.ConsoleCommands, parts.DialogCommands, SceneEffects.Of(parts, sounds, particles),
                parts.Log);
            orders = new OrderSystem(
                parts.Levels, parts.ModelLights, parts.Party.Members, parts.Settings, Holds, requests,
                parts.DialogCommands, parts.ConsoleCommands, parts.Log);
            records = new StoryTurn(parts, requests, () => Level);
            Saves = new SaveFiles(
                parts.Kinds, parts.ModelLights, parts.Weathers, parts.Spaces, animations, parts.Keys, parts.Texts,
                parts.Party.Records, parts.Magic.Bugs, parts.Magic.Devices);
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

        /// <summary>What lasts from level to level; null before one begins.</summary>
        public Story Story { get; private set; }

        /// <summary>The level being played; null when none is, or while one is being loaded.</summary>
        public Level Level { get; private set; }

        public bool IsLoading => loading != null;

        /// <summary>Whether there is no pointer now, as the mouse only turns the view of the leader.</summary>
        public bool IsPointerAway => Holds.Of(Things.Pointer) == Holder.Walking && leader.TurnsWithTheMouse;

        /// <summary>Begins a new game with a story just made. What was played before is dropped.</summary>
        public void Begin(Story story)
        {
            Leave();
            Story = story;
            records.Begin(story);
            dialogs.Begin(story);
        }

        /// <summary>Goes on with a save. What was played before is dropped. Its level is there some frames later.</summary>
        public void Continue(ISave save)
        {
            Leave();
            Story = save.Story();
            foreach (Member member in Story.Party.Everybody)
            {
                // The figures of a save are those of the moment, but what they go by may have changed since.
                parts.Party.Members.WorkOut(member);
            }

            records.Begin(Story);
            dialogs.TakeUp(Story);
            leaderClass = null;
            Enter(() => Entering.Make(parts, save), isNew: false);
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
        public void Enter(Func<Level> make, bool isNew = true)
        {
            Leave();
            this.isNew = isNew;
            loading = Task.Run(() =>
            {
                Level level = make();
                sounds.Sounds.Ahead(level);
                particles.Ahead(level);
                return level;
            });
        }

        /// <summary>Leaves the level, or the one on its way. All that was kept about it is dropped at once.</summary>
        public void Leave()
        {
            if (Level == null && !IsLoading)
            {
                return;
            }

            // First, as a window that closes can still ask for something in the level.
            dialogs.Leave();
            orders.Leave();
            scenes.Leave();
            Level = null;
            loading = null;
            nextMap = null;
            leader.Leave();
            sounds.Leave();
            particles.Leave();
            Shown.Patches.Clear();
            Shown.Veil = default;
            Shown.IsVeilAdded = false;
            Shown.WaterSwell = 0f;
            cutouts.Clear();
            moving = null;
            walking = null;
            animating = null;
            ordering = null;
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

            if (nextMap != null && !IsLoading)
            {
                EnterMap(nextMap, leaderClass, string.IsNullOrEmpty(nextStart) ? null : nextStart);
            }

            // Last, as it is heard from where the picture is seen from. Music goes on without a level too.
            sounds.Frame(Shown.Eye, HaltOfSounds());
        }

        // A menu and a tool stop the game, and what is heard of it.
        private Halt HaltOfSounds() => Holds.Of(Things.Time) >= Holder.Menu ? Halt.Game : Halt.Nothing;

        // One frame while nothing is being loaded.
        private void GoOn(FrameInput input)
        {
            // A menu and a tool read the keys themselves while they have them.
            keys.Pass(input.Keys, areTheGames: Holds.Of(Things.Keys) < Holder.Menu);
            parts.Console.Run();
            if (Level == null)
            {
                return;
            }

            if (Clock.IsTick)
            {
                Tick();
            }

            // What goes by frames follows here: orders, dialog, leader, scenes, battle, the choice of the view, animations,
            // effects.
            ordering.Frame();
            dialogs.Frame(leader.PointedAt);
            records.Frame();
            leader.Frame();
            scenes.Frame();
            ChooseView();
            animating.Frame();
            sounds.MoveFaces(HaltOfSounds());
            Shown.Patches.Clear();
            scenes.Show(Shown);
            particles.Frame(Shown.Eye, Shown.Patches);
            if (Level.Weather != null)
            {
                parts.Weathers.Advance(Level.Weather, Clock.Seconds);
            }

            Shown.Pointer = FloatingPointer;
            cutouts.Clear();
            dialogs.Paint(cutouts);
        }

        // Whoever asks is in the middle of his work in the level, so it is left at the end of the frame. The first of a
        // frame counts.
        private void Go(string mapName, string start)
        {
            if (nextMap == null)
            {
                nextMap = mapName;
                nextStart = start;
            }
        }

        // Who fills the picture or is not in it goes only for the leader's own view.
        private void ChooseView()
        {
            Holder holder = Holds.Of(Things.View);
            bool isLeaders = holder == Holder.Walking;
            Shown.Eye = Views[holder];
            Shown.Near = isLeaders ? leader.Near : Array.Empty<Entity>();
            Shown.Unseen = isLeaders ? leader.Unseen : null;
        }

        // One tick: all that moves in one loop over the entities, each by the one who drives it, and then the scenes.
        private void Tick()
        {
            Level.Ticks++;
            Level.Lights.Step = Level.Ticks;
            foreach (Entity entity in Level.Entities)
            {
                switch (entity.Driver)
                {
                    case Driver.Mover:
                        moving.Tick(entity);
                        break;
                    case Driver.Walk:
                        walking.Tick(entity);
                        break;
                }
            }

            scenes.Tick();
        }

        private void Load()
        {
            if (!loading.IsCompleted)
            {
                return;
            }

            if (!loading.IsCompletedSuccessfully)
            {
                Task<Level> failed = loading;
                Leave();
                // Throws what went wrong. There is no level then, and the program goes on.
                failed.GetAwaiter().GetResult();
            }

            Level made = loading.Result;
            if (parts.IsReady && picture.Prepare(made))
            {
                loading = null;
                Level = made;
                // What the level before has left for the console is done before the parts enter this one, which they do
                // here, in the order of the design's table, but after its dialogs are there. Its own first entry comes
                // when everybody is in it.
                string firstEntry = dialogs.Enter(made);
                parts.Console.Run();
                moving = movers.Enter(made);
                walking = walks.Enter(made, moving);
                leader.Enter(made, moving, walking);
                animating = animations.Enter(made);
                sounds.Enter(made, animating);
                particles.Enter(made);
                scenes.Enter(made, moving, leader.View);
                ordering = orders.Enter(made, Story ?? new Story(), isNew, moving, walking, leader.View);
                if (firstEntry != null)
                {
                    dialogs.Run(firstEntry);
                }
            }
        }
    }
}
