using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Animations;
using Overdue.Cutscenes;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Orders;
using Overdue.Painting;
using Overdue.Particles;
using Overdue.Scenes;
using Overdue.Settings;
using Overdue.Shops;
using Overdue.Showing;
using Overdue.Skills;
using Overdue.Stories;

namespace Overdue.Play
{
    /// <summary>
    /// All who have a share in a story and its level: it makes them, and says in which order they come in, act and
    /// leave. Which story and which level it is, <see cref="Game"/> decides.
    /// </summary>
    internal sealed class LevelTurn
    {
        private readonly Game game;
        private readonly Parts parts;
        private readonly LeaderTurn leader;
        private readonly SoundTurn sounds;
        private readonly DialogTurn dialogs;
        private readonly PeopleTurn people;
        private readonly TalkTurn talks;
        private readonly SkillTurn skills;
        private readonly IPhotoCamera camera;
        private readonly BattleTurn battles;
        private readonly IParticles particles;
        private readonly IScenes scenes;
        private readonly SceneSkip skip;
        private readonly StoryTurn records;
        private readonly ModelsAhead models;
        private readonly ScenesAhead scenesAhead;
        private readonly ReadingOn reading;

        // The level on its way for which the pictures on the party's models have been asked for; null for none.
        private Level pictured;

        // Whether the mouse only turned the view in the frame before.
        private bool wasMouseTurning;

        // Which frame everybody shows; null while there is no level.
        private IAnimationsRun animating;

        /// <param name="game">What everybody asks of it is there already, but its saves and its flow.</param>
        /// <param name="output">Null as long as nobody listens.</param>
        public LevelTurn(Game game, Parts parts, Choices choices, ISoundOutput output)
        {
            this.game = game;
            this.parts = parts;
            Requests = new Requests(
                parts.Console, parts.Log, (map, start) => game.Flow.Go(map, start), speed => leader.Throw(speed),
                entry => dialogs.Run(entry), (with, entry) => dialogs.Talk(with, entry), thing => skills.PickUp(thing),
                words => battles.Begin(words));
            sounds = new SoundTurn(parts, game.Clock, game.Holds, game.Heard, () => game.Level, output,
                () => game.IsStill, choices);
            Machine = new Machine(sounds.Sounds, game.Pointer);
            particles = new ParticleMaker(
                parts.Files, parts.Texts, parts.Models, parts.ModelFiles, parts.Pictures, game.Clock, parts.Dice,
                parts.Log);
            people = new PeopleTurn(
                parts, Requests, Machine, particles, game.Shown, game.Clock, game.Holds, choices);
            var leaderView = new LeaderView(
                game.Clock, game.Holds, game.Views, game.Pointer, parts.Settings, parts.ConsoleCommands);
            talks = new TalkTurn(
                parts, people.Talks, game.Clock, game.Holds, game.Views, game.Pointer, leaderView.Lens);
            dialogs = new DialogTurn(parts, Machine, game.Clock, game.Holds, game.Pointer, choices, talks);
            skills = new SkillTurn(parts, dialogs, Machine, game.Clock, game.Holds);
            camera = new PhotoCamera(
                dialogs.Painter, parts.Texts, parts.Keys, parts.Console, leaderView.Lens, Machine, game.Views,
                game.Holds, game.Clock, parts.DialogCommands, parts.ConsoleCommands, choices, parts.Log);
            leader = new LeaderTurn(
                new LeaderWalk(
                    game.Clock, game.Holds, parts.Keys, parts.Settings, parts.ConsoleCommands, () => game.Level),
                leaderView,
                new LeaderAhead(
                    game.Clock, game.Holds, game.Views, game.Pointer, game.FloatingPointer, parts.Keys, parts.Settings,
                    parts.ConsoleCommands, Requests));
            Animations = new SequencePlayer(parts.Models, parts.ModelFiles, parts.Texts, game.Clock, choices);
            models = new ModelsAhead(parts, game.IsMet);
            var cutscenes = new CutsceneSystem(choices);
            var player = new ScenePlayer(
                cutscenes, parts.Files, parts.Levels, Animations, game.Clock, game.Holds, game.Views,
                leaderView.Lens, Requests, parts.ConsoleCommands, parts.DialogCommands,
                SceneEffects.Of(parts, sounds, particles), parts.Log, choices)
            {
                Beginning = (script, name) => game.Flow.Note(script.Id, script.Title, name),
            };
            scenes = player;
            scenesAhead = new ScenesAhead(parts, dialogs.Dialogs, cutscenes, models, sounds.Sounds);
            battles = new BattleTurn(
                game, parts, this, player, leaderView.Lens, sounds, dialogs, models, scenesAhead, choices);
            skip = new SceneSkip(
                scenes, choices, game.Holds, parts.Keys, dialogs.Painter,
                () => battles.IsFought || dialogs.HasDrawn);
            records = new StoryTurn(
                game, parts, Requests, dialogs.Painter, Machine,
                () => IsAnswerWanted() || game.Holds.Of(Things.Keys) == Holder.Photographing);
            reading = new ReadingOn(parts);
        }

        public Requests Requests { get; }

        public Machine Machine { get; }

        public IAnimations Animations { get; }

        /// <summary>Paints all that lies over the level.</summary>
        public IPainter Painter => dialogs.Painter;

        /// <summary>For who looks into the files of the dialogs.</summary>
        public IDialogs Dialogs => dialogs.Dialogs;

        /// <summary>Whether the mouse only turns the view of the leader, as while he walks, and there is no pointer.</summary>
        public bool IsMouseTurning =>
            leader.TurnsWithTheMouse && game.Holds.Of(Things.Pointer) == Holder.Walking;

        /// <summary>Has the shop in which the player is.</summary>
        public IStoryOrders Orders => records.Orders;

        /// <summary>Knows what there is to do in the story.</summary>
        public IQuests Quests => records.Quests;

        /// <summary>Whether a dialog waits for the player. One that has opened a shop does.</summary>
        public bool IsAnswerWanted() => dialogs.IsAnswerWanted() || Orders.Shop != null;

        /// <summary>A new story begins. No level is there.</summary>
        public void Begin(Story story)
        {
            records.Begin(story);
            dialogs.Begin(story);
            scenes.BeginStory();
        }

        /// <summary>A story of a save goes on. No level is there.</summary>
        public void TakeUp(Story story)
        {
            records.Begin(story);
            dialogs.TakeUp(story);
            sounds.TakeUp();
            scenes.BeginStory();
        }

        /// <summary>The party of a story that was saved between two levels is one again. No level is there.</summary>
        public void EndSplit(Story story) => people.EndSplit(story);

        /// <summary>What the dialogs know of the level of a save is not wanted, as another is entered.</summary>
        public void GiveUpSavedLevel() => dialogs.GiveUpSavedLevel();

        /// <summary>The number of a variable of the story.</summary>
        public float Number(string name) => dialogs.Number(name);

        /// <summary>
        /// Gets ready what a level will need, and who comes into it with the player. Asked on another thread, while
        /// nobody changes the story.
        /// </summary>
        public void Ahead(Level level)
        {
            sounds.Sounds.Ahead(level);
            particles.Ahead(level);
            models.AskForParty(game.Story);
            scenesAhead.AskForFirst(FilesOf(level, game.Story));
        }

        /// <summary>
        /// Whether all is read that a level on its way needs. What is on the models of the party and of the first scenes
        /// can only be asked for when they are read, which is done here.
        /// </summary>
        public bool IsRead(Level made)
        {
            if (parts.IsReady && pictured != made)
            {
                pictured = made;
                models.AskForPicturesOfParty(game.Story);
                scenesAhead.AskForPicturesOfFirst();
            }

            return parts.IsReady;
        }

        /// <summary>Everybody comes into the level, in the order of the design's table.</summary>
        /// <param name="story">Null for none.</param>
        /// <param name="isNew">Whether nobody has been in it yet.</param>
        /// <returns>The entry of the dialogs that has to run when all is there; null for none of its own.</returns>
        public string Enter(Level made, Story story, bool isNew)
        {
            // What the level before has left for the console is done before the others enter this one, but after its
            // dialogs are there. Its own first entry comes when everybody is in it.
            string firstEntry = dialogs.Enter(made);
            parts.Console.Run();
            people.Enter(made);
            leader.Enter(made, people);
            talks.Enter(made, leader);
            animating = Animations.Enter(made);
            sounds.Enter(made, animating);
            particles.Enter(made);
            scenes.Enter(made, people.Moving, leader.View);
            people.BringIn(story, isNew, leader);
            skills.Enter(made, story, people, leader);
            if (story != null)
            {
                camera.Enter(made, story);
            }

            battles.Enter(made, story, people);
            ReadAhead(made, story);
            return firstEntry;
        }

        /// <summary>Runs an entry of the dialogs; null for none.</summary>
        public void Run(string entry)
        {
            if (entry != null)
            {
                dialogs.Run(entry);
            }
        }

        /// <summary>Everybody who works in the level lets go of it, while it is still there.</summary>
        public void Close(bool isStoryOver)
        {
            pictured = null;
            reading.Leave();

            // First of these, as a window that closes can still ask for something in the level.
            dialogs.Leave(isStoryOver);
            battles.Leave();
            skills.Leave();
            camera.Leave();
            talks.Leave();
            people.Leave();
            scenes.Leave();
        }

        /// <summary>To be asked behind <see cref="Close"/>, when the level is gone.</summary>
        public void Leave()
        {
            leader.Leave();
            sounds.Leave();
            particles.Leave();
            animating = null;
            wasMouseTurning = false;
        }

        /// <summary>A key goes down while the game has the keys.</summary>
        /// <returns>Whether it is for nobody else.</returns>
        public bool Press(string key) =>
            battles.PressPage(key) || dialogs.Press(key) || battles.Press(key);

        /// <summary>
        /// The player holds the key that skips a scene, or not. Asked before the lines of the console run.
        /// </summary>
        public void Skip(bool isHeld, float seconds) => skip.Frame(isHeld, seconds);

        /// <summary>What the pointer is on. Asked at the beginning of each frame, also without a level.</summary>
        public void Point() => dialogs.Point();

        /// <summary>One tick: all that moves in the level, who fights, and then the scenes.</summary>
        public void Tick()
        {
            people.Tick();
            skills.Tick();
            battles.Tick();
            scenes.Tick();
        }

        /// <summary>What goes by frames: orders, dialogs, the view of a talk, the leader, scenes, a battle.</summary>
        public void Frame()
        {
            people.Frame();
            dialogs.Frame(leader.PointedAt);
            talks.Frame();
            skills.Frame();
            camera.Frame();
            leader.Frame();
            scenes.Frame();
            battles.Frame();
            CenterPointer();
            if (game.Story != null && !battles.HasBattle)
            {
                records.Limit();
            }
        }

        /// <summary>The rest of the frame, by what is seen: whose view counts, animations, effects, the weather.</summary>
        public void Look(PictureTurn picture)
        {
            picture.Choose(game.Holds.Of(Things.View), game.Views, leader);
            animating.Frame();
            sounds.MoveFaces();
            Shown shown = game.Shown;
            shown.Patches.Clear();
            scenes.Show(shown);
            battles.Show(shown);
            particles.Frame(shown.Eye, shown.Patches);
            if (game.Level.Weather != null)
            {
                parts.Weathers.Advance(game.Level.Weather, game.Clock.Seconds);
            }
        }

        /// <summary>
        /// Tells the player what is new in the story. Asked behind <see cref="Look"/>, as long as the level is seen.
        /// </summary>
        public void Tell()
        {
            if (game.Story != null)
            {
                records.Tell();
            }
        }

        /// <summary>Adds what lies over the level.</summary>
        public void Paint(List<Cutout> to)
        {
            float bars = game.Shown.BarHeight;
            if (bars > 0f)
            {
                to.Add(Cutout.Above(bars, Vector4.UnitW));
                to.Add(Cutout.Below(Cutout.SCREEN_HEIGHT - bars, Vector4.UnitW));
            }

            camera.Paint(to);
            battles.Paint(to);
            dialogs.Paint(to);
            battles.PaintPointer(to);
            skills.Paint(to);
            skip.Paint(to);
            records.Paint(to);
        }

        /// <summary>
        /// What is heard. Asked last in each frame, as it is heard from where the picture is seen from. Music goes on
        /// without a level too. Behind it the level has something read that it needs later.
        /// </summary>
        /// <param name="isSeen">Whether the picture is of this level, and not still of what was before it.</param>
        public void Hear(bool isSeen)
        {
            sounds.Frame(game.Shown.Eye, isSeen);
            reading.Frame();
        }

        // A pointer that goes away as the mouse begins to turn the view is seen again in the middle of the picture.
        private void CenterPointer()
        {
            bool isTurning = IsMouseTurning;
            if (isTurning && !wasMouseTurning)
            {
                Machine.MovePointer(new Vector2(Cutout.SCREEN_WIDTH, Cutout.SCREEN_HEIGHT) / 2f);
            }

            wasMouseTurning = isTurning;
        }

        // The dialogs of a save are open already. Those of a level that is new have the name of its map.
        private static string[] FilesOf(Level level, Story story) =>
            (story?.Open.Files ?? Enumerable.Empty<string>()).Append(level.Map.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        // Those who come in with a scene are few, and the camera shows them at once, so they go before who fights.
        private void ReadAhead(Level level, Story story)
        {
            if (story != null)
            {
                string[] files = story.Open.Files.ToArray();
                Func<IEnumerable<Action>> battle = battles.Ahead.Finder(level, story);
                reading.Enter(() => scenesAhead.Find(files).Concat(battle()));
            }
        }
    }
}
