using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>The page on which the player begins a new game, goes on with a saved one and saves.</summary>
    public sealed class GamesPage : IMenuPage
    {
        // The parts that the line that opened the menu can want.
        private const int NEW_GAME = 1, LOAD = 2, SAVE = 3;

        // The setting for more than plain pictures.
        private const string FANCY = "u_usefancy2dgraphics";

        // Where the pointer goes for the list of the saved games: right above it.
        private const int LIST_X = 358, LIST_Y = 64;

        private readonly IGameTexts texts;
        private readonly IMachine machine;
        private readonly ISettings settings;
        private readonly GamesSheet sheet;
        private readonly KeptGames games;
        private readonly NewGameColumn newGame;
        private readonly LoadColumn load;
        private readonly SaveColumn save;
        private readonly GamesColumns columns;
        private readonly GamesColumn[] painted;
        private GamesVisit visit;
        private int wanted;
        private bool isShown;

        public GamesPage(
            IPainter painter, IPanels panels, IGameTexts texts, IMachine machine, ISettings settings, IFlow flow,
            ISavedGames savedGames, IPictures pictures)
        {
            this.texts = texts;
            this.machine = machine;
            this.settings = settings;
            var tools = new GamesTools(painter, panels, texts, machine);
            sheet = new GamesSheet(tools);
            games = new KeptGames(savedGames, settings);
            newGame = new NewGameColumn(tools, sheet, flow);
            load = new LoadColumn(tools, sheet, games, flow);
            save = new SaveColumn(tools, sheet, games, settings, flow, pictures, ReadGamesIfShown);
            columns = new GamesColumns(newGame, load, save);
            painted = new GamesColumn[] { newGame, save, load };
        }

        public string Name => texts.Text("Universe");

        public string Help => texts.Text("StartOrLoadUniverse");

        public bool CanOpen => true;

        public Control First => columns.First;

        public Control Last => columns.Last;

        /// <summary>He is led on when no column can be used.</summary>
        public bool LetsPass => true;

        private bool IsFancy => settings.Number(FANCY) != 0f;

        public void Open(IMenuDesk desk)
        {
            visit = new GamesVisit(desk, machine);
            wanted = 0;
            Array.ForEach(painted, column => column.Open(visit));
        }

        public void Show(int item)
        {
            isShown = true;
            wanted = item;
            ReadGames();
            SetBacks();
            columns.Show(visit.Desk.Board);
        }

        public void Hide()
        {
            isShown = false;
            columns.Hide();
        }

        public void GoOn() => save.GoOn();

        public void Frame()
        {
            if (games.AreAnothers)
            {
                ReadGames();
            }

            int item = wanted;
            wanted = 0;
            GoToWanted(item);
            columns.Frame();
            SetBacks();
        }

        public bool Press(string key, HeldKeys held) => columns.Press(key, held);

        public bool MayLeave(bool closes, Action go) => true;

        public void PaintUnder(List<Cutout> to)
        {
            sheet.PaintPanel(to);
            bool isFancy = IsFancy;
            Array.ForEach(painted, column => column.PaintFrame(to, isFancy));
            columns.Chosen?.PaintSheet(to, isFancy);
        }

        public void PaintOver(List<Cutout> to) => Array.ForEach(painted, column => column.PaintName(to));

        private void SetBacks()
        {
            bool isFancy = IsFancy;
            Array.ForEach(painted, column => column.SetBacks(isFancy));
        }

        private void GoToWanted(int item)
        {
            switch (item)
            {
                case NEW_GAME:
                    ShutAllBut(newGame);
                    columns.GoTo(newGame, newGame.Entry);
                    break;
                case LOAD:
                    ShutAllBut(load);
                    columns.Choose(load);
                    visit.Desk.Board.WithKeys = null;
                    machine.MovePointer(new Vector2(LIST_X, LIST_Y));
                    break;
                case SAVE:
                    ShutAllBut(save);
                    if (!save.IsDim)
                    {
                        columns.GoTo(save, save.FirstSlot);
                    }

                    break;
            }
        }

        private void ShutAllBut(GamesColumn wantedColumn)
        {
            foreach (GamesColumn column in painted)
            {
                if (column != wantedColumn)
                {
                    column.Shut();
                }
            }
        }

        // It reads them as it is shown in any case, and the game does not wait for a list that nobody sees.
        private void ReadGamesIfShown()
        {
            if (isShown)
            {
                ReadGames();
            }
        }

        private void ReadGames()
        {
            games.Read();
            load.Fill();
            save.Fill();
        }
    }
}
