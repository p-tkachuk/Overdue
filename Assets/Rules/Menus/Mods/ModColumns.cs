using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>
    /// The three columns of the page side by side. At most one of them is chosen, and never an empty one.
    /// </summary>
    internal sealed class ModColumns
    {
        private const int GAMES_LEFT = 208, PLANETS_LEFT = 351, SCENES_LEFT = 494;

        // Which of the moving pictures each has.
        private const int GAMES_PICTURE = 1, PLANETS_PICTURE = 2, SCENES_PICTURE = 0;

        private const int GAME_LIST_LEFT = 213, SCENE_LIST_LEFT = 499, LIST_TOP = 69;
        private const int LIST_WIDTH = 110, GAME_LIST_HEIGHT = 165, SCENE_LIST_HEIGHT = 168, ROW_WIDTH = 105;
        private const string GAME_FONT = "_anoxnarrow", SCENE_FONT = "_anox6";

        // For how many seconds is said that a wanted column is empty.
        private const float SAID = 0.02f;

        private IMenuDesk desk;

        public ModColumns(IGameTexts texts)
        {
            Games = new ModColumn(
                GAMES_LEFT, texts.Text("ApeArcadeInLines"), GAMES_PICTURE,
                texts.Text("NoApeArcadeGamesCurrentlyAvailable"),
                List(GAME_LIST_LEFT, GAME_LIST_HEIGHT, GAME_FONT, texts.Text("ChooseArcadeGameHelp")));
            var planets = new ModColumn(
                PLANETS_LEFT, texts.Text("OtherPlanets"), PLANETS_PICTURE,
                texts.Text("NoUserCreatedPlanetsCurrentlyAvailable"), null);
            Scenes = new ModColumn(
                SCENES_LEFT, texts.Text("ViewCinematics"), SCENES_PICTURE,
                texts.Text("NoInGameCinematicsCurrentlyAvailable"),
                List(SCENE_LIST_LEFT, SCENE_LIST_HEIGHT, SCENE_FONT, texts.Text("ChooseCinematicHelp")));
            All = new[] { Games, planets, Scenes };
        }

        /// <summary>From the left.</summary>
        public IReadOnlyList<ModColumn> All { get; }

        public ModColumn Games { get; }

        public ModColumn Scenes { get; }

        /// <summary>Null for none.</summary>
        public ModColumn Chosen => All.FirstOrDefault(one => one.IsChosen);

        /// <summary>The menu opens.</summary>
        public void Open(IMenuDesk desk) => this.desk = desk;

        /// <summary>Puts all controls on the board, with no column chosen.</summary>
        /// <param name="wanted">The number of the column that is wanted, from 1; any other for none.</param>
        public void Show(int wanted)
        {
            Choose(null);
            foreach (Control control in Controls())
            {
                desk.Board.Add(control);
            }

            ModColumn column = All.ElementAtOrDefault(wanted - 1);
            if (column == null)
            {
                return;
            }

            if (column.IsEmpty)
            {
                desk.Say(column.EmptyHelp, SAID);
            }
            else
            {
                Choose(column);
            }
        }

        public void Hide()
        {
            foreach (Control control in Controls())
            {
                desk.Board.Remove(control);
            }
        }

        /// <summary>A column is chosen by its list, which has got the keys, or else by pointing at it.</summary>
        public void Frame()
        {
            ModColumn wanted = Of(desk.Board.WithKeys);
            if (wanted == null || wanted.IsChosen || wanted.IsEmpty)
            {
                Control pointedAt = desk.Board.PointedAt;
                wanted = All.FirstOrDefault(one => one.Button == pointedAt);
            }

            if (wanted != null && !wanted.IsEmpty)
            {
                Choose(wanted);
            }
        }

        /// <summary>The list of the column that was chosen before loses the keys.</summary>
        /// <param name="column">One that is not empty; null for none.</param>
        public void Choose(ModColumn column)
        {
            ModColumn before = Chosen;
            if (before == column)
            {
                return;
            }

            if (before != null)
            {
                before.IsChosen = false;
                if (desk.Board.WithKeys == before.List)
                {
                    desk.Board.WithKeys = null;
                }
            }

            if (column != null)
            {
                column.IsChosen = true;
            }
        }

        /// <summary>The column whose list a control is; null for any other control and for null.</summary>
        public ModColumn Of(Control list) => list == null ? null : All.FirstOrDefault(one => one.List == list);

        private static PickList List(int left, int height, string font, string help) => new PickList(left, LIST_TOP)
        {
            Width = LIST_WIDTH,
            Height = height,
            Font = font,
            Help = help,
            Columns = new[] { ROW_WIDTH },
            TextColor = ModColors.CYAN,
            ChosenColor = ModColors.CHOSEN,
        };

        // What is put on the board first lies over the rest, so the buttons lie over the lists.
        private IEnumerable<Control> Controls() => All.Select(one => (Control)one.Button)
            .Concat(All.Where(one => one.List != null).Select(one => one.List));
    }
}
