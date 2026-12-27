using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>The five controls in the panel of the users, with their looks and the ways between them.</summary>
    internal sealed class UsersControls
    {
        private const string FONT = "_anoxthin", QUIT_FONT = "_standardthin";

        // The name of the text that is the help of all but one in a game.
        private const string NOT_NOW = "RestartToLogIn";

        private const int QUIT_LEFT = 105, QUIT_TOP = 210, QUIT_WIDTH = 97;
        private const int FIELD_LEFT = 61, FIELD_TOP = 289, FIELD_WIDTH = 130, FIELD_HEIGHT = 24, MOST_LETTERS = 32;
        private const int NEW_LEFT = 60, LOG_IN_LEFT = 128, BUTTON_TOP = 323, BUTTON_WIDTH = 64, BUTTON_HEIGHT = 16;
        private const int LIST_LEFT = 58, LIST_TOP = 343, LIST_WIDTH = 136, LIST_HEIGHT = 80, CELL_WIDTH = 130;

        private readonly GamesTools tools;
        private readonly Control[] all;

        public UsersControls(GamesTools tools)
        {
            this.tools = tools;
            Quit = new PushButton(QUIT_LEFT, QUIT_TOP)
            {
                Width = QUIT_WIDTH, Height = BUTTON_HEIGHT, Font = QUIT_FONT, Text = tools.Text("Quit"),
                Help = tools.Text("ExitAnachronox"), Picture = GamesTools.PathOf("fs_bar"),
                BrightPicture = GamesTools.PathOf("fs_barmo"), PressedPicture = GamesTools.PathOf("fs_barhi"),
                DimPicture = GamesTools.PathOf("fs_bardk"),
            };
            Field = new EditField(FIELD_LEFT, FIELD_TOP)
            {
                Width = FIELD_WIDTH, Height = FIELD_HEIGHT, Font = GamesTools.TITLE_FONT,
                MostLetters = MOST_LETTERS,
            };
            NewUser = MakeButton(NEW_LEFT, "NewUser");
            LogIn = MakeButton(LOG_IN_LEFT, "LogIn");
            List = new PickList(LIST_LEFT, LIST_TOP)
            {
                Width = LIST_WIDTH, Height = LIST_HEIGHT, Font = FONT, TextColor = GamesTools.CYAN,
                ChosenColor = GamesTools.CHOSEN, Columns = new[] { CELL_WIDTH },
            };
            all = new Control[] { Quit, Field, NewUser, LogIn, List };
            Quit.Ways = new Ways { Next = Field };
            NewUser.Ways = new Ways { Left = Field, Right = List, Up = Field, Down = List, Before = Quit };
            LogIn.Ways = new Ways { Left = Field, Right = List, Up = Field, Down = List, Before = Quit };
            LeadBy(null);
        }

        public PushButton Quit { get; }

        public EditField Field { get; }

        public PushButton NewUser { get; }

        public PushButton LogIn { get; }

        public PickList List { get; }

        /// <summary>Has the help say what can be done, or that it cannot be done in a game.</summary>
        public void SetHelp(bool isInGame)
        {
            Field.Help = tools.Text(isInGame ? NOT_NOW : "UserNameHelp");
            NewUser.Help = tools.Text(isInGame ? NOT_NOW : "NewUserHelp");
            LogIn.Help = tools.Text(isInGame ? NOT_NOW : "LogInHelp");
            List.Help = tools.Text(isInGame ? NOT_NOW : "UserListHelp");
        }

        /// <summary>Puts a text into the field, with the mark at its start.</summary>
        public void Write(string text) => (Field.Text, Field.Mark, Field.First) = (text, 0, 0);

        /// <param name="names">The rows of the list, which begins with the first.</param>
        /// <param name="chosen">The number of the row that is chosen; below 0 for none.</param>
        public void Fill(IEnumerable<string> names, int chosen)
        {
            List.Rows.Clear();
            List.Rows.AddRange(names.Select(name => new ListRow(name)));
            (List.Chosen, List.Top) = (chosen, 0);
        }

        /// <summary>Has the ways lead by the one of the two buttons that can be used.</summary>
        /// <param name="usable">Null for none.</param>
        public void LeadBy(PushButton usable)
        {
            Field.Ways = new Ways { Up = List, Down = usable ?? (Control)List, Before = Quit };
            List.Ways = new Ways { Left = usable ?? (Control)Field, Right = Field, Before = Quit };
        }

        public void Show(IControlBoard board) => Array.ForEach(all, board.Add);

        public void Hide(IControlBoard board) => Array.ForEach(all, board.Remove);

        private PushButton MakeButton(int left, string text) => new PushButton(left, BUTTON_TOP)
        {
            Width = BUTTON_WIDTH, Height = BUTTON_HEIGHT, Font = FONT, TextColor = GamesTools.CYAN,
            Text = tools.Text(text),
            Picture = GamesTools.PathOf("mm_user1_dim"), BrightPicture = GamesTools.PathOf("mm_user1_dim_hi"),
            PressedPicture = GamesTools.PathOf("mm_user1_bright"),
            DimPicture = GamesTools.PathOf("mm_user1_dim_dead"),
        };
    }
}
