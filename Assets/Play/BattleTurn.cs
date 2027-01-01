using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Battles;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Scenes;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Play
{
    /// <summary>
    /// The battles: it makes their pieces, and gives them their share of a tick, of a frame, of the keys and of what is
    /// seen.
    /// </summary>
    internal sealed class BattleTurn
    {
        private const string POINTER = "graphics/mouse_cursor";

        private readonly Game game;
        private readonly DialogTurn dialogs;
        private readonly IPainter painter;
        private readonly IBattles battles;
        private readonly IBattleScreen screen;
        private readonly IBattleMarks marks;
        private readonly IBattleResults results;
        private readonly BattlesAhead ahead;

        // Null while there is no level, and in one that is played without a story.
        private IBattlesRun running;

        /// <param name="game">What everybody asks of it is there already, but its saves and its flow.</param>
        /// <param name="lens">The one that the view of the leader has.</param>
        /// <param name="models">For who fights.</param>
        /// <param name="scenesAhead">For the scenes of the battles.</param>
        /// <param name="choices">What the player has chosen in the start menu.</param>
        public BattleTurn(
            Game game, Parts parts, LevelTurn turn, ScenePlayer scenes, ILens lens, SoundTurn sounds, DialogTurn dialogs,
            ModelsAhead models, ScenesAhead scenesAhead, Choices choices)
        {
            this.game = game;
            this.dialogs = dialogs;
            painter = dialogs.Painter;
            var records = parts.Party.Records;
            var members = parts.Party.Members;
            var things = parts.Party.Things;
            IDevices devices = parts.Magic.Devices;
            var field = new BattleField();
            var files = new BattleFiles(parts.Files, parts.Log);
            ahead = new BattlesAhead(parts, files, sounds.Sounds, dialogs, models, scenesAhead);
            var stage = new BattleStage(parts.Levels, parts.Kinds, records, things, scenes, parts.Log);
            var view = new BattleView(game.Views, game.Holds, lens);
            var effects = new FighterEffects(records, things, members, parts.Dice);
            var fighters = new Fighters(records, members, things, parts.Drops, effects, choices);
            var blows = new Blows(records, members, things, effects, parts.Dice);
            var tactician = new Tactician(field, name => dialogs.Number(name), parts.Dice, ShareOfTheSecond);
            var deeds = new BattleDeeds(
                scenes, stage, field, blows, effects, tactician, view, things, records, parts.Texts, sounds.Sounds,
                parts.Dice, parts.Files, choices, parts.Log);
            var spells = new BattleSpells(
                scenes, field, blows, effects, parts.Spells, devices, parts.Magic.Bugs, things, records, view, parts.Texts,
                parts.Files, choices);
            var choice = new PlayersChoice(
                new ControlBoard(painter, game.Pointer, game.Clock, turn.Machine.MovePointer, choices), game.Pointer,
                field, effects, things, records, devices, parts.Spells, view, parts.Texts, turn.Machine, game.Clock,
                choices);
            screen = new BattleScreen(
                choice, painter, new Panels(painter, game.Clock), records, game.Clock, choices);
            marks = new BattleMarks(choice, painter, game.Clock);
            results = new BattleResults(painter, parts.Texts, members, turn.Machine, game.Clock);
            battles = new BattleSystem(
                new BattlePieces
                {
                    Files = files, Field = field, Stage = stage, Fighters = fighters, Effects = effects, Deeds = deeds,
                    Turns = new BattleTurns(
                        deeds, spells, effects, tactician, stage, fighters, view, files, parts.Texts, choices,
                        parts.Log),
                    Spells = spells, View = view, Choice = choice, Screen = screen, Results = results,
                    Commands = new BattleCommands(
                        parts.DialogCommands, parts.ConsoleCommands, turn.Requests, records, things, effects, view,
                        marks, parts.Log),
                },
                members, records, scenes, sounds.Music, sounds.BattleMusic, game.Holds, game.Views, game.Clock,
                parts.Dice, parts.Log);
            scenes.GlidingBack = view.AwaitGlide;
        }

        /// <summary>Whether somebody fights, so that the scenes that play are the battle's.</summary>
        public bool IsFought => Current != null && Current.Phase != Phase.Opening;

        /// <summary>Whether there is a battle, from the moment in which it begins.</summary>
        public bool HasBattle => Current != null;

        private Battle Current => running?.Current;

        private bool IsScreenSeen => Current?.Phase is Phase.Arriving or Phase.Fighting;

        // A window over the battle has the pointer while it wants an answer.
        private bool IsPointers =>
            game.Holds.Of(Things.Pointer) < Holder.Menu && !results.IsOpen && !dialogs.IsAnswerWanted();

        /// <summary>To be asked when everybody else is in the level, before the first entry of the dialogs.</summary>
        /// <param name="story">Null for none. Then nobody fights.</param>
        public void Enter(Level level, Story story, PeopleTurn people)
        {
            running = story == null
                ? null
                : battles.Enter(level, story, dialogs.Running, people.Walking, people.Ordering);
        }

        /// <summary>To be asked when the windows of the dialogs are closed, and before the scenes leave.</summary>
        public void Leave()
        {
            running?.Leave();
            running = null;
        }

        /// <summary>Begins one at once.</summary>
        /// <param name="words">As a dialog writes them.</param>
        public void Begin(string words) => running?.Begin(words);

        /// <summary>One tick, before that of the scenes.</summary>
        public void Tick() => running?.Tick();

        /// <summary>One frame, after that of the scenes.</summary>
        public void Frame()
        {
            running?.Frame();
            if (IsScreenSeen)
            {
                screen.Frame(IsPointers);
            }
        }

        /// <summary>Knows what the battles of a level will ask for.</summary>
        public BattlesAhead Ahead => ahead;

        /// <summary>Adds what is marked in the level. Asked when the view has been chosen.</summary>
        public void Show(Shown shown)
        {
            if (Current != null)
            {
                marks.Show(Current, shown);
            }
        }

        /// <summary>A key goes down, and the pages behind a battle have it before the windows of the dialogs.</summary>
        /// <returns>Whether it is for nobody else.</returns>
        public bool PressPage(string key) => results.Press(key);

        /// <summary>A key goes down that no window has taken.</summary>
        /// <returns>Whether it is for nobody else.</returns>
        public bool Press(string key) => IsScreenSeen && screen.Press(key);

        /// <summary>Adds what lies over the level and under the windows of the dialogs.</summary>
        public void Paint(List<Cutout> to)
        {
            // Until it is shown, the screen still has the battle before.
            if (IsFought)
            {
                marks.Paint(to);
                screen.Paint(to);
            }

            results.Paint(to);
        }

        /// <summary>Adds the pointer over all, while it is the battle's.</summary>
        public void PaintPointer(List<Cutout> to)
        {
            // Over the scene of the end too.
            if (IsFought && IsPointers)
            {
                int first = to.Count;
                painter.Picture(to, POINTER, game.Pointer.Place, null, Vector4.One);
                Cutout.Free(to, first);
            }
        }

        // The game draws lots for a fighter's plan anew in each second: all that are drawn in one are the same.
        private static float ShareOfTheSecond()
        {
            long seconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return (seconds * 214013 + 2531011 & 0x7FFFFFFF) / 2147483648f;
        }
    }
}
