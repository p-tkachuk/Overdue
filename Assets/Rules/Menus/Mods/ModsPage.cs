using System;
using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// The page on which the player plays the small games that he has found, and watches the scenes that he has seen.
    /// </summary>
    public sealed class ModsPage : IMenuPage
    {
        private readonly IGameTexts texts;
        private readonly ModColumns columns;
        private readonly ModOffers offers;
        private readonly ModStarter starter;
        private readonly ModKeys keys;
        private readonly ModPainting painting;
        private IMenuDesk desk;

        /// <param name="dialogs">Gets the two commands with which dialogs tell of small games.</param>
        /// <param name="folder">Where the program keeps files of its own.</param>
        /// <param name="log">Takes a line for whoever looks for a fault.</param>
        public ModsPage(
            IPainter painter, IPanels panels, IGameTexts texts, IMachine machine, ISettings settings, IFlow flow,
            IGameFiles files, ICommands dialogs, IRequests requests, string folder, Action<string> log)
        {
            this.texts = texts;
            columns = new ModColumns(texts);
            starter = new ModStarter(texts, machine);
            var games = new ModGames(new ModGameFiles(files, folder, log), dialogs, requests);
            offers = new ModOffers(columns, games, flow, starter);
            keys = new ModKeys(columns);
            painting = new ModPainting(painter, panels, texts, settings, columns, offers);
        }

        public string Name => texts.Text("Mods");

        public string Help => texts.Text("ModsMenuHelp");

        public bool CanOpen => true;

        public bool LetsPass => true;

        public Control First => FirstOf(columns.Games, columns.Scenes);

        public Control Last => FirstOf(columns.Scenes, columns.Games);

        public void Open(IMenuDesk desk)
        {
            this.desk = desk;
            columns.Open(desk);
            starter.Open(desk);
            keys.Open(desk);
            offers.Fill();
        }

        public void Show(int item)
        {
            keys.Show();
            columns.Show(item);
        }

        public void Hide() => columns.Hide();

        public void Frame()
        {
            keys.Frame();
            columns.Frame();
        }

        public bool Press(string key, HeldKeys held) => keys.Press(key, held);

        public bool MayLeave(bool closes, Action go) => true;

        public void PaintUnder(List<Cutout> to) => painting.PaintUnder(to, desk.Board.WithKeys);

        public void PaintOver(List<Cutout> to) => painting.PaintOver(to);

        private static Control FirstOf(ModColumn one, ModColumn other) =>
            !one.IsEmpty ? one.List : !other.IsEmpty ? other.List : null;
    }
}
