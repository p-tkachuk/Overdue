using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Flow;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>The column in which a new game begins, with a button for each difficulty.</summary>
    internal sealed class NewGameColumn : GamesColumn
    {
        private const int LEFT = 208, PICTURE = 1;

        private const int BUTTON_LEFT = 220, BUTTON_TOP = 70, BUTTON_APART = 59, BUTTON_WIDTH = 96, BUTTON_HEIGHT = 48;

        // How far below a line its bullet stands, where the line ends, and how far below it the next one begins.
        private const int BULLET_DOWN = 3, LINE_RIGHT = 390, LINE_GAP = 5;

        // The size of the room for the text that is there without a difficulty, and where it ends.
        private const int ROOM_WIDTH = 175, ROOM_END = 457;

        private const string BULLET = "@";

        private static readonly IReadOnlyList<Grade> GRADES = new[]
        {
            new Grade(
                Difficulty.Easy, "ReallyEasy", "StartEasyGame", "fs_reallyeasy", "EnemiesDealLessDamageToPlayers",
                "PlayersDealMoreDamageToEnemies", "SaveGameAnywhereDuringFreePlay"),
            new Grade(
                Difficulty.Normal, "NormalDifficulty", "StartNormalGame", "fs_normal",
                "EnemiesAndPlayersDealNormalDamage", "SaveGamePossibleOnlyAtTimeminders"),
            new Grade(
                Difficulty.Hard, "WayTooHard", "StartHardGame", "fs_waytoohard", "EnemiesDealMoreDamageToPlayers",
                "PlayersDealLessDamageToEnemies", "SaveGamePossibleOnlyAtTimeminders", "ForExperiencedPlayers"),
        };

        private readonly IFlow flow;
        private readonly PushButton[] buttons;

        public NewGameColumn(GamesTools tools, GamesSheet sheet, IFlow flow)
            : base(tools, sheet, LEFT, "NewUniverse", PICTURE)
        {
            this.flow = flow;
            buttons = GRADES.Select(Make).ToArray();
            LeadRound(buttons);
        }

        public override IReadOnlyList<Control> Controls => buttons;

        /// <summary>The one in the middle.</summary>
        public override Control Entry => buttons[1];

        public override void PaintSheet(List<Cutout> to, bool isFancy)
        {
            Sheet.PaintPicturePlace(to);
            Sheet.PaintHead(to, "StartNewUniverse");
            int chosen = Array.IndexOf(buttons, Visit.Desk.Board.WithKeys);
            if (chosen < 0)
            {
                Sheet.PaintNoise(to);
                Tools.Painter.Font(GamesTools.TITLE_FONT)?.Middle(
                    to, Tools.Text("SelectAGameDifficulty"), GamesSheet.LEFT, Sheet.Top, ROOM_WIDTH,
                    ROOM_END - Sheet.Top, Vector4.One);
            }
            else
            {
                PaintGrade(to, GRADES[chosen]);
            }
        }

        private void PaintGrade(List<Cutout> to, Grade grade)
        {
            int y = Sheet.Head(to, Tools.Text(grade.Name), Sheet.Top);
            IFont font = Tools.Painter.Font(GamesTools.TEXT_FONT);
            foreach (string line in grade.Lines)
            {
                Tools.Write(to, GamesTools.SMALL_FONT, BULLET, GamesSheet.LEFT, y + BULLET_DOWN, Vector4.One);
                var room = new TextRoom(GamesSheet.LINE_LEFT, LINE_RIGHT, GamesSheet.LINE_LEFT, y);
                y = (font?.Flow(to, Tools.Text(line), room, Vector4.One) ?? y) + LINE_GAP;
            }

            Sheet.PaintPicture(to, grade.Picture);
        }

        private PushButton Make(Grade grade, int row)
        {
            PushButton button = MakeButton(
                BUTTON_LEFT, BUTTON_TOP + row * BUTTON_APART, BUTTON_WIDTH, BUTTON_HEIGHT);
            button.Text = Tools.Text(grade.Name);
            button.Help = Tools.Text(grade.Help);
            button.Font = GamesTools.TITLE_FONT;
            button.IsWrapped = true;
            button.Clicked = () => Begin(grade.Difficulty);
            return button;
        }

        private void Begin(Difficulty difficulty)
        {
            Tools.Play(GamesTools.OKAY);
            Visit.LeaveFor(() => flow.BeginNewGame(difficulty), agreed => Tools.Ask(
                "NewGame", "AbortGameWarning", "NewGameQuestion", "NewGameYesHelp", "KeepPlayingTheCurrentGame",
                agreed));
        }

        /// <summary>A difficulty, with the names of the texts and of the picture that tell of it.</summary>
        private sealed class Grade
        {
            public Grade(Difficulty difficulty, string name, string help, string picture, params string[] lines)
            {
                Difficulty = difficulty;
                Name = name;
                Help = help;
                Picture = picture;
                Lines = lines;
            }

            public Difficulty Difficulty { get; }

            public string Name { get; }

            public string Help { get; }

            public string Picture { get; }

            public IReadOnlyList<string> Lines { get; }
        }
    }
}
