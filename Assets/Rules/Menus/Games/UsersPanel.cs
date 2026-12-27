using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// The panel beside every page of the main menu, in which the player says who he is, and with which he ends the
    /// program.
    /// </summary>
    public sealed class UsersPanel : IMenuPanel
    {
        private const float SAID_SECONDS = 2f;

        private const int LEFT = 56, TOP = 270, WIDTH = 140, HEIGHT = 153;

        // The frame round the list is not quite as high as the list.
        private const int LIST_HEIGHT = 78;

        private const int LABEL_LEFT = 59, LABEL_TOP = 273, VERSION_LEFT = 4, VERSION_TOP = 448;

        private const string VERSION_FONT = "_thinshadow";

        private static readonly Vector4 BACK = new Vector4(1f, 1f, 1f, 255f) / byte.MaxValue;
        private static readonly Vector4 VERSION_COLOR = new Vector4(0.5f, 1f, 0.8f, 0.5f);

        private readonly GamesTools tools;
        private readonly IMachine machine;
        private readonly ISettings settings;
        private readonly UsersControls controls;
        private IMenuDesk desk;
        private bool isInGame;

        // Whether the one who plays had to stay as this was looked up last. Only the program can be ended then.
        private bool isFixed;

        // The last name that was one, and those of the users as they were asked for last.
        private string name;
        private IReadOnlyList<string> users = Array.Empty<string>();
        private string label;

        public UsersPanel(
            IPainter painter, IPanels panels, IGameTexts texts, IMachine machine, ISettings settings)
        {
            this.machine = machine;
            this.settings = settings;
            tools = new GamesTools(painter, panels, texts, machine);
            controls = new UsersControls(tools);
            controls.Quit.Clicked = Quit;
            controls.Field.Finished = Enter;
            controls.NewUser.Clicked = () => LogInBy(controls.NewUser);
            controls.LogIn.Clicked = () => LogInBy(controls.LogIn);
            controls.List.HasChosen = () => tools.Play(GamesTools.MOVE);
            controls.List.Started = TakeRow;
        }

        public Control First => controls.Quit;

        public Control Last => controls.Field.IsDim ? (Control)controls.Quit : controls.Field;

        public void Open(IMenuDesk desk)
        {
            this.desk = desk;
            isInGame = desk.WhyNotSave != SaveHindrance.NoGame;
            controls.SetHelp(isInGame);
            LookWhetherFixed();
            Begin();
        }

        public void Show(int item) => controls.Show(desk.Board);

        public void Hide() => controls.Hide(desk.Board);

        public void Frame()
        {
            if (desk.IsUserFixed != isFixed)
            {
                LookWhetherFixed();
                SetButtons();
            }
        }

        public bool Press(string key, HeldKeys held) => false;

        public void PaintUnder(List<Cutout> to)
        {
            var from = new Vector2(LEFT, TOP);
            var size = new Vector2(WIDTH, HEIGHT);
            to.Add(new Cutout(from, from + size, BACK));
            tools.Panels.Panel(to, from, size, tools.Text("SenderNet"));
            PaintFrame(to, controls.List, LIST_HEIGHT);
            PaintFrame(to, controls.Field, controls.Field.Height);
            tools.Write(to, GamesTools.HEAD_FONT, label, LABEL_LEFT, LABEL_TOP, GamesTools.CYAN);
            tools.Write(to, VERSION_FONT, tools.Text("GameVersion"), VERSION_LEFT, VERSION_TOP, VERSION_COLOR);
        }

        public void PaintOver(List<Cutout> to)
        {
        }

        private static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        private void LookWhetherFixed()
        {
            isFixed = desk.IsUserFixed;
            controls.Field.IsDim = controls.List.IsDim = isFixed;
        }

        // Shows who plays, as the menu opens and after somebody has logged in.
        private void Begin()
        {
            name = settings.User;
            users = settings.Users();
            int playing = users.TakeWhile(user => !IsSame(user, name)).Count();
            bool isGuest = playing == users.Count;
            label = tools.Text(isGuest ? "GuestLabel" : "KnownUserLabel");
            if (isInGame)
            {
                controls.Fill(new[] { name }, -1);
                controls.Write(string.Empty);
                controls.NewUser.IsDim = controls.LogIn.IsDim = isFixed;
                controls.LeadBy(null);
            }
            else
            {
                controls.Fill(users, isGuest ? -1 : playing);
                controls.Write(name);
                TakeName();
            }
        }

        // The player is done with the name in the field.
        private void Enter()
        {
            if (!isInGame || controls.Field.Text.Length > 0)
            {
                users = settings.Users();
                TakeName();
            }
        }

        private void TakeName()
        {
            string entered = controls.Field.Text;
            if (settings.IsUserName(entered))
            {
                name = entered;
            }
            else
            {
                controls.Write(name);
                desk.Say(tools.Text("InvalidUsername"), SAID_SECONDS);
            }

            SetButtons();
        }

        private void SetButtons()
        {
            bool isKnown = users.Any(user => IsSame(user, name));
            bool isNew = !isInGame && !isKnown;
            bool isAnother = !isInGame && isKnown && !IsSame(settings.User, name);
            controls.NewUser.IsDim = isFixed || !isNew;
            controls.LogIn.IsDim = isFixed || !isAnother;
            controls.LeadBy(isNew ? controls.NewUser : isAnother ? controls.LogIn : null);
        }

        // One that has got dim can still have the keys, and is clicked with them.
        private void LogInBy(Control button)
        {
            if (button.IsDim)
            {
                return;
            }

            if (!isInGame)
            {
                settings.Load(users.FirstOrDefault(user => IsSame(user, name)) ?? name);
                Begin();
                desk.Say(tools.Text("UserLoginComplete"), SAID_SECONDS);
            }

            tools.Play(GamesTools.WORK);
        }

        private void TakeRow()
        {
            PickList list = controls.List;
            if (list.Chosen >= 0 && list.Chosen < list.Rows.Count)
            {
                controls.Write(list.Rows[list.Chosen].Cells[0]);
                Enter();
                tools.Play(GamesTools.OKAY);
            }
        }

        private void Quit()
        {
            tools.Play(GamesTools.OKAY);
            desk.Ask(tools.Ask(
                "QuitGame", "QuitWarning", "QuitQuestion", "QuitAnachronox", "KeepPlayingAnachronox",
                () => desk.Close(machine.Quit)));
        }

        private void PaintFrame(List<Cutout> to, Control control, int height) => tools.Panels.Panel(
            to, new Vector2(control.X, control.Y), new Vector2(control.Width, height), null,
            desk.Board.WithKeys == control);
    }
}
