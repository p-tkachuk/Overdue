using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Flow;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>The column with the list of the saved games, in which the player goes on with one.</summary>
    internal sealed class LoadColumn : GamesColumn
    {
        private const int LEFT = 351, PICTURE = 0;

        private const int LIST_LEFT = 356, LIST_TOP = 69, LIST_WIDTH = 110, LIST_HEIGHT = 168, CELL_WIDTH = 105;

        private const int LINE_WIDTH = 350;

        // What stands before the name of a game that the player has saved.
        private const string MARK = "*";

        private static readonly Vector4 SHADE_COLOR = new Vector4(1f, 1f, 1f, 0.9f);

        private readonly KeptGames games;
        private readonly IFlow flow;
        private readonly PickList list;
        private readonly Control[] controls;

        public LoadColumn(GamesTools tools, GamesSheet sheet, KeptGames games, IFlow flow)
            : base(tools, sheet, LEFT, "RestoreUniverse", PICTURE)
        {
            this.games = games;
            this.flow = flow;
            list = new PickList(LIST_LEFT, LIST_TOP)
            {
                Width = LIST_WIDTH, Height = LIST_HEIGHT, Font = GamesTools.SMALL_FONT, TextColor = GamesTools.CYAN,
                ChosenColor = GamesTools.CHOSEN, Columns = new[] { CELL_WIDTH },
                HasChosen = () => tools.Play(GamesTools.MOVE), Started = Load,
            };
            controls = new Control[] { list };
        }

        public override IReadOnlyList<Control> Controls => controls;

        /// <summary>The list, also when it is empty.</summary>
        public override Control Entry => list;

        public override Control EntryFromOutside => games.All.Count > 0 ? list : null;

        private KeptGame Chosen =>
            list.Chosen >= 0 && list.Chosen < games.All.Count ? games.All[list.Chosen] : null;

        /// <summary>The saved games have been asked for anew.</summary>
        public void Fill()
        {
            list.Rows.Clear();
            list.Rows.AddRange(games.All.Select(game =>
                new ListRow($"{GamesText.HoursAndMinutes(game.Saved.Played, 1)} {TitleOf(game)}")));
            (list.Chosen, list.Top) = (-1, 0);
        }

        public override void PaintSheet(List<Cutout> to, bool isFancy)
        {
            if (isFancy)
            {
                Tools.Painter.Picture(to, GamesTools.PathOf(SHADE), From, Size, SHADE_COLOR);
            }

            Tools.Panels.Panel(
                to, new Vector2(LIST_LEFT, LIST_TOP), new Vector2(LIST_WIDTH, LIST_HEIGHT), null,
                Visit.Desk.Board.WithKeys == list);
            Sheet.PaintHead(to, "RestoreSavedUniverse");
            KeptGame chosen = Chosen;
            if (chosen == null)
            {
                Sheet.Head(to, Tools.Text("SelectedSlot"), Sheet.Top);
            }
            else
            {
                int y = Sheet.Head(to, Tools.Text("SelectedSlotNamed") + TitleOf(chosen), Sheet.Top);
                Sheet.Lines(to, Tell(chosen.Saved), y, LINE_WIDTH);
            }

            Sheet.PaintCurrent(to, Visit, LINE_WIDTH);
        }

        private static string TitleOf(KeptGame game) => game.Saved.Slot == null ? game.Name : MARK + game.Name;

        private IEnumerable<string> Tell(SavedGame game)
        {
            string[] ofFile =
            {
                Tools.Text("DateFile", GamesText.Date(game.Written), game.File),
                Tools.Text("GameTime", GamesText.WithSeconds(game.Played)),
            };
            IEnumerable<string> ofComment = game.Slot == null
                ? GamesText.Pieces(game.Comment).Skip(1)
                : new[] { Tools.Text("ManualSavegame"), GamesText.BeforeName(game.Comment) };
            return ofFile.Concat(ofComment);
        }

        private void Load()
        {
            KeptGame chosen = Chosen;
            if (chosen == null)
            {
                return;
            }

            Tools.Play(GamesTools.OKAY);
            Visit.LeaveFor(() => flow.Load(chosen.Saved.Name), agreed => Tools.Ask(
                "RestoreGame", "RestoreGameWarning", "RestoreQuestion", "RestoreYesHelp", "KeepPlayingTheCurrentGame",
                agreed));
        }
    }
}
