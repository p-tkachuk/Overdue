using System;
using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Holding;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Menus
{
    /// <summary>
    /// The main menu and the party's menu without what is on their pages: opening and closing, the bars, the keys, the
    /// line of help, and the box in which the player is asked something.
    /// </summary>
    public sealed class MenuFrame : IScreen
    {
        // The line that puts the view behind the leader.
        private const string VIEW_BACK = "caminit";

        // Numbers of the story: 1 forbids the menus, and what a closed menu puts to 0.
        private const string FORBIDDEN = "anox_interface_active", OUT_OF_GAME = "anox_game_not_in_progress";

        private const Things TAKEN = Things.Keys | Things.Pointer | Things.Time;

        private readonly MenuTools tools;
        private readonly IFlow flow;
        private readonly IRequests requests;
        private readonly Holds holds;
        private readonly Func<bool> isAnswerWanted;
        private readonly MenuKind mainMenu;
        private readonly MenuKind partyMenu;
        private Story story;
        private OpenMenu open;

        /// <param name="mainPages">The four pages of the main menu, in the order of their bars.</param>
        /// <param name="users">The panel beside each of them.</param>
        /// <param name="partyPages">The four pages of the party's menu.</param>
        /// <param name="board">Where the controls of the menus are. It is for nobody else.</param>
        /// <param name="questionBoard">Where the answers to a question are. It is for nobody else either.</param>
        /// <param name="console">Gets the lines that open the menus.</param>
        /// <param name="isAnswerWanted">Whether a window of a dialog is open that waits for the player.</param>
        public MenuFrame(
            IReadOnlyList<IMenuPage> mainPages, IMenuPanel users, IReadOnlyList<IMenuPage> partyPages,
            IControlBoard board, IControlBoard questionBoard, IPainter painter, IPanels panels, IGameTexts texts,
            ISettings settings, IFlow flow, IMachine machine, IRequests requests, ICommands console, Holds holds,
            Clock clock, Func<bool> isAnswerWanted)
        {
            this.flow = flow;
            this.requests = requests;
            this.holds = holds;
            this.isAnswerWanted = isAnswerWanted;
            tools = new MenuTools(board, questionBoard, painter, panels, texts, settings, machine, clock);
            board.Bars = MakeBarLook();
            mainMenu = new MenuKind(mainPages, users, "universe", "options", "mods", "credits")
            {
                OtherText = "Fatima", OtherHelp = "SwitchToFatima", ExitText = "ExitMenu",
            };
            partyMenu = new MenuKind(partyPages, null, "goals", "equipment", "elementor", "collectables")
            {
                OtherText = "Menu", OtherHelp = "SwitchToTheMainMenu", ExitText = "Exit",
            };
            console.Add("mainmenu", call => Open(mainMenu, call));
            console.Add("fatstat", call => Open(partyMenu, call));
        }

        public bool IsOpen => open != null;

        public void Begin(Story story)
        {
            if (IsOpen)
            {
                End();
            }

            this.story = story;
        }

        public void Press(string key, HeldKeys held) => open.Press(key, held);

        public void Type(char letter) => open.Type(letter);

        public void Frame()
        {
            mainMenu.GoOn();
            partyMenu.GoOn();
            if (IsOpen)
            {
                open.Frame();
            }
            else
            {
                tools.QuestionBoard.Frame(false);
                tools.Board.Frame(false);
            }
        }

        public void Paint(List<Cutout> to) => open.Paint(to);

        private static BarLook MakeBarLook() => new BarLook
        {
            Slider = MenuTools.PathOf("fs_slidey1"),
            SliderLit = MenuTools.PathOf("fs_slidey1hi"),
            UpperArrow = MenuTools.PathOf("fs_upar"),
            UpperArrowLit = MenuTools.PathOf("fs_uparmo"),
            UpperArrowPressed = MenuTools.PathOf("fs_uparhi"),
            LowerArrow = MenuTools.PathOf("fs_dwnar"),
            LowerArrowLit = MenuTools.PathOf("fs_dwnarmo"),
            LowerArrowPressed = MenuTools.PathOf("fs_dwnarhi"),
            Frame = MenuTools.PathOf("fs_border"),
        };

        // Behind the name of the line stand the word of a page and the number of one of its parts, or nothing.
        private void Open(MenuKind kind, ICall call)
        {
            int page = call.Count > 0 ? kind.PageOf(call.Word(0)) : 0;
            if (page >= 0)
            {
                Open(kind, page, (int)call.Number(1));
            }
        }

        private void Open(MenuKind kind, int page, int item)
        {
            if (IsOpen || !MayOpen())
            {
                return;
            }

            SaveHindrance whyNotSave = flow.WhyNotSave();
            if (!kind.IsMain && whyNotSave == SaveHindrance.NoGame)
            {
                return;
            }

            requests.RunLine(VIEW_BACK);
            holds.Take(Holder.Menu, TAKEN);
            MenuKind other = kind.IsMain ? partyMenu : mainMenu;
            open = new OpenMenu(kind, tools, story, whyNotSave, Close, () => Open(other, 0, 0));
            open.Begin(page, item);
        }

        private bool MayOpen() =>
            story != null && holds.Of(Things.Leader) < Holder.Battle && !isAnswerWanted()
            && story.Variables.Number(FORBIDDEN) != 1.0;

        private void Close(Action then)
        {
            End();
            story.Variables.Set(OUT_OF_GAME, 0.0);
            tools.Settings.Apply(SettingsFor.Program);
            tools.Settings.Apply(SettingsFor.Standing);
            tools.Settings.Save();
            then?.Invoke();
        }

        private void End()
        {
            open.End();
            holds.LetGo(Holder.Menu, TAKEN);
            open = null;
        }
    }
}
