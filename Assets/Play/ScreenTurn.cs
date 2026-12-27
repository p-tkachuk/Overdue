using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Menus;
using Overdue.Painting;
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
        private readonly IScreen[] all;

        /// <param name="game">Its saves and its flow have to be there.</param>
        public ScreenTurn(Game game, Parts parts, LevelTurn turn)
        {
            painter = turn.Painter;
            pointer = game.Pointer;
            var panels = new Panels(painter, game.Clock);
            all = new IScreen[] { Menus(game, parts, turn, panels) };
        }

        /// <summary>The one that is open; null when none is.</summary>
        public IScreen Open => Array.Find(all, screen => screen.IsOpen);

        /// <summary>A story begins, a new one or one of a save, before the first entry of its dialogs runs.</summary>
        public void Begin(Story story)
        {
            foreach (IScreen screen in all)
            {
                screen.Begin(story);
            }
        }

        /// <summary>One frame, behind the keys and the lines of the console. Asked without a level too.</summary>
        public void Frame()
        {
            foreach (IScreen screen in all)
            {
                screen.Frame();
            }
        }

        /// <summary>Adds the open screen, and the pointer over it.</summary>
        public void Paint(List<Cutout> to)
        {
            Open.Paint(to);
            painter.Picture(to, POINTER, pointer.Place, null, Vector4.One);
        }

        private static IScreen Menus(Game game, Parts parts, LevelTurn turn, IPanels panels)
        {
            IControlBoard MakeBoard() =>
                new ControlBoard(turn.Painter, game.Pointer, game.Clock, turn.Machine.MovePointer);

            var ofMain = new IMenuPage[]
            {
                new GamesPage(
                    turn.Painter, panels, parts.Texts, turn.Machine, parts.Settings, game.Flow, game.SavedGames,
                    parts.PictureFiles),
                new ComingPage("Options"), new ComingPage("Mods"),
                new CreditsPage(parts.Files, parts.Texts, turn.Painter, game.Clock),
            };
            var ofParty = new IMenuPage[]
            {
                new ComingPage("Goals"), new ComingPage("Party"), new ComingPage("Elementor"),
                new ComingPage("Collectables"),
            };
            return new MenuFrame(
                ofMain, new UsersPanel(turn.Painter, panels, parts.Texts, turn.Machine, parts.Settings), ofParty,
                MakeBoard(), MakeBoard(), turn.Painter, panels, parts.Texts, parts.Settings, game.Flow, turn.Machine,
                turn.Requests, parts.ConsoleCommands, game.Holds, game.Clock, turn.IsAnswerWanted);
        }
    }
}
