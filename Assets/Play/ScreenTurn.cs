using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Screens;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Play
{
    /// <summary>
    /// The screens that take everything from the player while they are open. It makes them, and gives them their share of
    /// a frame. One at most is open.
    /// </summary>
    internal sealed class ScreenTurn
    {
        private const string POINTER = "graphics/mouse_cursor";

        private readonly IPainter painter;
        private readonly Pointer pointer;
        private readonly IScreen menus;
        private readonly IScreen[] all;

        /// <param name="game">Its saves and its flow have to be there.</param>
        public ScreenTurn(Game game, Parts parts, LevelTurn turn)
        {
            painter = turn.Painter;
            pointer = game.Pointer;
            var panels = new Panels(painter, game.Clock);
            menus = Menus(game, parts, turn, panels);
            all = new IScreen[]
            {
                menus,
                new ShopScreen(
                    turn.Orders, Board(game, parts, turn), painter, panels, parts.Party.Things, parts.Party.Records,
                    parts.Texts, turn.Machine, game.Holds, game.Clock, pointer),
            };
        }

        /// <summary>The one that is open; null when none is.</summary>
        public IScreen Open => Array.Find(all, screen => screen.IsOpen);

        /// <summary>Whether that is a menu.</summary>
        public bool HasMenu => menus.IsOpen;

        /// <summary>A story begins, a new one or one of a save, before the first entry of its dialogs runs.</summary>
        public void Begin(Story story)
        {
            foreach (IScreen screen in all)
            {
                screen.Begin(story);
            }
        }

        /// <summary>One frame, behind the keys and the lines of the console. Asked without a level too.</summary>
        /// <param name="isStill">Whether there is a pause, in which only a menu can still come and go.</param>
        public void Frame(bool isStill)
        {
            foreach (IScreen screen in all)
            {
                if (!isStill || screen == menus)
                {
                    screen.Frame();
                }
            }
        }

        /// <summary>Adds the open screen, and the pointer over it.</summary>
        public void Paint(List<Cutout> to)
        {
            Open.Paint(to);
            int first = to.Count;
            painter.Picture(to, POINTER, pointer.Place, null, Vector4.One);
            Cutout.Free(to, first);
        }

        private static IControlBoard Board(Game game, Parts parts, LevelTurn turn) =>
            new ControlBoard(turn.Painter, game.Pointer, game.Clock, turn.Machine.MovePointer, parts.Choices);

        private static IScreen Menus(Game game, Parts parts, LevelTurn turn, IPanels panels)
        {
            IControlBoard board = Board(game, parts, turn);
            var bench = new BenchPainter(
                turn.Painter, panels, board, parts.Texts, parts.Magic.Devices, parts.Magic.Bugs, parts.Spells,
                parts.Party.Things, game.Pointer, game.Clock, parts.Dice);
            var sheets = new MemberSheets(
                turn.Painter, panels, parts.Texts, parts.Party.Members, parts.Party.Things, parts.Party.Records,
                parts.Magic.Devices, parts.Spells, game.Clock);
            var ofMain = new IMenuPage[]
            {
                new GamesPage(
                    turn.Painter, panels, parts.Texts, turn.Machine, parts.Settings, game.Flow, game.SavedGames,
                    parts.PictureFiles),
                new OptionsPage(turn.Painter, panels, parts.Texts, turn.Machine, parts.Settings, parts.Keys),
                new ModsPage(
                    turn.Painter, panels, parts.Texts, turn.Machine, parts.Settings, game.Flow, parts.Files,
                    parts.DialogCommands, turn.Requests, parts.ModsFolder, parts.Log),
                new CreditsPage(parts.Files, parts.Texts, turn.Painter, game.Clock),
            };
            var ofParty = new IMenuPage[]
            {
                new GoalsPage(
                    turn.Painter, panels, parts.Texts, turn.Machine, parts.Files, parts.Party.Records, turn.Quests),
                new PartyPage(
                    turn.Painter, panels, sheets, parts.Party.Things, parts.Magic.Devices, parts.Spells,
                    parts.Party.Records, parts.Texts, turn.Machine, turn.Requests),
                new BenchPage(
                    parts.Magic.Devices, parts.Magic.Bugs, parts.Party.Things, parts.Texts, turn.Machine, game.Pointer,
                    game.Clock, bench),
                new CollectablesPage(turn.Painter, panels, parts.Texts),
            };
            return new MenuFrame(
                ofMain, new UsersPanel(turn.Painter, panels, parts.Texts, turn.Machine, parts.Settings), ofParty,
                board, Board(game, parts, turn), turn.Painter, panels, parts.Texts, parts.Settings, game.Flow, turn.Machine,
                turn.Requests, parts.ConsoleCommands, game.Holds, game.Clock, turn.IsAnswerWanted);
        }
    }
}
