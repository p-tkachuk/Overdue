using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>The page on which the player changes the options of the game, its keys and its view.</summary>
    public sealed class OptionsPage : IMenuPage
    {
        // The sheet below the columns.
        private const int LEFT = 208, TOP = 255, WIDTH = 406, HEIGHT = 202;

        private readonly OptionTools tools;
        private readonly OptionNumbers numbers;
        private readonly OptionColumns columns;
        private readonly OptionGameColumn game;
        private readonly OptionSetup keySetup;
        private readonly OptionSetup exploreSetup;
        private readonly OptionSetup interactiveSetup;
        private IMenuDesk desk;
        private OptionFocus focus;

        // The user whose settings have been read.
        private string user;

        // The one that is open, null for none, and the button that opened it.
        private OptionSetup setup;
        private Control opener;

        public OptionsPage(
            IPainter painter, IPanels panels, IGameTexts texts, IMachine machine, ISettings settings, IKeys keys)
        {
            tools = new OptionTools(painter, panels, texts, machine);
            numbers = new OptionNumbers(settings);
            game = new OptionGameColumn(tools, numbers, OpenSetup);
            columns = new OptionColumns(
                game, new OptionVideoColumn(tools, numbers, (text, seconds) => desk.Say(text, seconds)),
                new OptionAudioColumn(tools, numbers));
            keySetup = new OptionKeySetup(tools, keys, CloseSetup);
            exploreSetup = new OptionViewSetup(tools, numbers, "e_", "ExploreModeSetup", false, CloseSetup);
            interactiveSetup = new OptionViewSetup(tools, numbers, "i_", "InteractiveModeSetup", true, CloseSetup);
        }

        public string Name => tools.Text("Options");

        public string Help => tools.Text("SetGameOptions");

        public bool CanOpen => true;

        public Control First => setup?.First ?? columns.First;

        public Control Last => setup?.Last ?? columns.Last;

        public void Open(IMenuDesk desk)
        {
            this.desk = desk;
            focus = new OptionFocus(desk.Board);
            Read();
        }

        public void Show(int item) => columns.Show(desk.Board, focus);

        public void Hide()
        {
            DropSetup();
            columns.Hide();
        }

        public void Frame()
        {
            focus.Look();
            if (numbers.User != user)
            {
                DropSetup();
                Read();
            }

            columns.Frame();
            if (setup != null)
            {
                Control at = desk.Board.PointedAt;
                setup.Frame(columns.Has(at) || setup.Has(at) ? at : null);
            }
        }

        public bool Press(string key, HeldKeys held)
        {
            focus.Look();
            if (setup == null)
            {
                return columns.Press(key, held);
            }

            if (OptionWays.IsSame(key, OptionWays.ESCAPE))
            {
                setup.Cancel();
                return true;
            }

            return (OptionWays.IsSame(key, OptionWays.LEFT) || OptionWays.IsSame(key, OptionWays.RIGHT))
                && setup.HoldsSides(focus.Last);
        }

        public bool MayLeave(bool closes, Action go)
        {
            if (setup == null || !setup.HasChange)
            {
                return true;
            }

            desk.Ask(setup.Questions.Leave(closes, () =>
            {
                DropSetup();
                go();
            }));
            return false;
        }

        public void PaintUnder(List<Cutout> to)
        {
            var from = new Vector2(LEFT, TOP);
            tools.Panels.Panel(to, from, new Vector2(WIDTH, HEIGHT));
            int head = setup?.HeadHeight ?? tools.UsualHead;
            to.Add(new Cutout(from, from + new Vector2(WIDTH, head), OptionTools.GREY));
            columns.Paint(to, numbers.IsFancy);
            columns.PaintSheet(to);
            setup?.PaintUnder(to);
        }

        public void PaintOver(List<Cutout> to)
        {
            columns.PaintCaptions(to);
            setup?.PaintOver(to);
        }

        private void Read()
        {
            user = numbers.User;
            columns.Read();
        }

        private void OpenSetup(Control by)
        {
            opener = by;
            setup = by == game.Keys ? keySetup : by == game.Explore ? exploreSetup : interactiveSetup;
            columns.StandBack(true);
            setup.Open(desk);
            desk.IsUserFixed = true;
            focus.Give(setup.First);
        }

        private void CloseSetup()
        {
            DropSetup();
            columns.GoTo(opener);
        }

        // It is gone, and what has not been accepted is lost.
        private void DropSetup()
        {
            if (setup != null)
            {
                setup.Hide();
                setup = null;
                desk.IsUserFixed = false;
                columns.StandBack(false);
            }
        }
    }
}
