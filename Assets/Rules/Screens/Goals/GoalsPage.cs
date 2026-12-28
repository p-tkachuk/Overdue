using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Basics;
using Overdue.Files;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Shops;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// The page on which the player reads what there is to do, and about the areas of the game.
    /// </summary>
    public sealed class GoalsPage : IMenuPage
    {
        // The rows of the list before those of the areas.
        private const int ALL_ROW = 0, CURRENT_ROW = 1, FIRST_AREA_ROW = 2;

        // The name of a text.
        private const string ALL_AREAS = "AllAreas";

        private const string INFORMATION = "gameflow/fatima/glossary", INFORMATION_OF_ALL = INFORMATION + "0.txt";

        private const string HINT_FONT = "_anox10";

        private readonly PageLook look;
        private readonly IMachine machine;
        private readonly IGameFiles files;
        private readonly IGameRecords records;
        private readonly IQuests quests;

        // New each time that the menu opens.
        private IMenuDesk desk;
        private GoalsControls controls;
        private IReadOnlyList<GameArea> areas;

        // The area that is shown; null for all.
        private GameArea shown;
        private bool hasGoals;
        private int pointedAt;

        // Whether the button says that the parts of the goals are listed too. It is asked once more as the next menu
        // opens.
        private bool isEverything = true;

        public GoalsPage(
            IPainter painter, IPanels panels, IGameTexts texts, IMachine machine, IGameFiles files,
            IGameRecords records, IQuests quests)
        {
            look = new PageLook(painter, panels, texts);
            this.machine = machine;
            this.files = files;
            this.records = records;
            this.quests = quests;
        }

        public string Name => look.Text("Goals");

        public string Help => look.Text("ViewQuestsAndInformation");

        public bool CanOpen => true;

        public Control First => controls?.Areas;

        public Control Last => controls?.Information;

        public void Open(IMenuDesk desk)
        {
            this.desk = desk;
            areas = GameArea.InUse(desk.Story, records);
            string[] firstRows = { look.Text(ALL_AREAS), look.Text("CurrentArea") };
            controls = new GoalsControls(
                look.Text("SelectAreaHelp"), firstRows.Concat(areas.Select(area => area.Name)));
            controls.Areas.HasChosen = ChooseArea;
            controls.Button.Clicked = () => List(!isEverything);
            pointedAt = controls.Areas.PointedAt;
            shown = null;

            // A menu that was closed with the overview has its first list like that, but the button does not say so.
            bool wasEverything = isEverything;
            isEverything = true;
            Fill(wasEverything);
        }

        public void Show(int item) => controls.AddTo(desk.Board);

        public void Hide() => controls.RemoveFrom(desk.Board);

        public void Frame()
        {
            int row = controls.Areas.PointedAt;
            if (row >= 0 && row != pointedAt)
            {
                ScreenSounds.Play(machine, ScreenSounds.MOVE);
            }

            pointedAt = row;
        }

        public bool Press(string key, HeldKeys held)
        {
            switch (key)
            {
                case "+":
                case "=":
                case "KP_PLUS":
                    List(true);
                    return true;
                case "-":
                case "KP_MINUS":
                    List(false);
                    return true;
                default:
                    return false;
            }
        }

        public bool MayLeave(bool closes, Action go) => true;

        public void PaintUnder(List<Cutout> to)
        {
            PaintBox(to, controls.Quests, look.Text(isEverything ? "QuestsExpanded" : "Quests"));
            PaintBox(to, controls.Information, look.Text("Information"));
            PaintBox(to, controls.Areas, null);
            if (!hasGoals)
            {
                look.PaintMiddle(
                    to, HINT_FONT, look.Text("NoGoals"), PlaceOf(controls.Quests), SizeOf(controls.Quests),
                    Vector4.One);
            }
        }

        public void PaintOver(List<Cutout> to)
        {
        }

        private static Vector2 PlaceOf(Control control) => new Vector2(control.X, control.Y);

        private static Vector2 SizeOf(Control control) => new Vector2(control.Width, control.Height);

        private void PaintBox(List<Cutout> to, Control control, string title) =>
            look.PaintBox(to, PlaceOf(control), SizeOf(control), title, desk.Board.WithKeys == control);

        private void ChooseArea()
        {
            int row = controls.Areas.Chosen;
            GameArea chosen = null;
            if (row >= FIRST_AREA_ROW)
            {
                chosen = areas[row - FIRST_AREA_ROW];
            }
            else if (row == CURRENT_ROW)
            {
                chosen = GameArea.CurrentOf(desk.Story);
            }

            // Where the party is can be unknown. Then what is shown stays.
            if (chosen != null || row == ALL_ROW)
            {
                shown = chosen;
                Fill(isEverything);
            }

            ScreenSounds.Play(machine, ScreenSounds.OKAY);
        }

        private void List(bool everything)
        {
            isEverything = everything;
            Fill(everything);
            ScreenSounds.Play(machine, ScreenSounds.OKAY);
        }

        /// <summary>Has the boxes and the button say what there is about the area that is shown.</summary>
        /// <param name="hasParts">Whether the parts of the goals are listed too.</param>
        private void Fill(bool hasParts)
        {
            string name = shown?.Name ?? look.Text(ALL_AREAS);
            IReadOnlyList<Goal> goals = quests.Goals(desk.Story.Quests, shown?.Name);
            hasGoals = goals.Count > 0;
            Fill(controls.Quests, look.Text("QuestsFor", name), GoalLines.Of(goals, hasParts));
            Fill(controls.Information, look.Text("InformationFor", name), ReadInformation());

            controls.Button.Picture = PageLook.PathOf(isEverything ? "fs_minus" : "fs_plus");
            controls.Button.Help = look.Text(isEverything ? "ViewQuestOverview" : "ViewExpandedQuests");
        }

        private void Fill(TextBox box, string help, IEnumerable<string> texts)
        {
            box.Help = help;
            box.Top = 0;
            box.Lines.Clear();
            foreach (string text in texts)
            {
                desk.Board.Write(box, text);
            }
        }

        /// <returns>One text, or none when there is nothing about the area.</returns>
        private IEnumerable<string> ReadInformation()
        {
            string path = shown == null ? INFORMATION_OF_ALL : $"{INFORMATION}_{shown.Word}.txt";

            // The last byte is not for the player.
            return files.TryRead(path, out byte[] file) && file.Length > 0
                ? new[] { GameText.ENCODING.GetString(file, 0, file.Length - 1) }
                : Array.Empty<string>();
        }
    }
}
