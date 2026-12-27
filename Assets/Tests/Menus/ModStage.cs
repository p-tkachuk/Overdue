using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Basics;
using Overdue.Flow;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// The page with everything around it made up. Its columns are "Games", "Planets" and "Scenes", its lists "games"
    /// and "scenes". Its own file is below the temp folder, and is deleted at the end.
    /// </summary>
    internal sealed class ModStage : IDisposable
    {
        private const int COLUMN_HEIGHT = 220, MIDDLE = 300, RIGHT = 450;
        private const string FILE = "addons.txt";

        private IMenuPage page;

        public ModStage()
        {
            Folder = Path.Combine(Path.GetTempPath(), "overdue-mods-" + Guid.NewGuid());
            Desk = new ModDesk(Board, Asked);
            Flow = new ModFlow(Asked);
        }

        /// <summary>All that was asked of the parts around, in its order. <see cref="Taken"/> empties it.</summary>
        public List<string> Asked { get; } = new List<string>();

        public ModPainter Painter { get; } = new ModPainter();

        public ModBoard Board { get; } = new ModBoard();

        public ModDesk Desk { get; }

        public ModFlow Flow { get; }

        public ModFiles Files { get; } = new ModFiles();

        public ModCommands Dialogs { get; private set; } = new ModCommands();

        /// <summary>Whether the player wants more than plain pictures.</summary>
        public ModSettings Settings { get; } = new ModSettings();

        public List<string> Log { get; } = new List<string>();

        /// <summary>The program's own folder. It is not there as long as nobody has written into it.</summary>
        public string Folder { get; }

        /// <summary>The page. It is made when it is wanted first, so that its files can be written before.</summary>
        public IMenuPage Page => page ??= new ModsPage(
            Painter, Painter, new ModTexts(), new ModMachine(Asked), Settings, Flow, Files, Dialogs,
            new ModRequests(Asked), Folder, Log.Add);

        /// <summary>The lists that the player sees.</summary>
        public string[] Seen => Board.Controls.Where(one => !one.IsHidden && !one.IsUnseen).Select(NameOf).ToArray();

        public string WithKeys => NameOf(Board.WithKeys);

        /// <summary>The names in the list of the games.</summary>
        public string[] Games => List("games").Rows.Select(row => string.Join("|", row.Cells)).ToArray();

        /// <summary>The game's own file, as somebody has written it.</summary>
        public void WriteGames(string text) => Files.Texts[FILE] = text;

        /// <summary>The program's own.</summary>
        public void WriteOwn(string text)
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(OwnPath, text, GameText.ENCODING);
        }

        /// <summary>The lines of the program's own; none without a file.</summary>
        public string[] ReadOwn() =>
            File.Exists(OwnPath) ? File.ReadAllLines(OwnPath, GameText.ENCODING) : Array.Empty<string>();

        public string OwnPath => Path.Combine(Folder, FILE);

        /// <summary>The dialogs tell of a small game: its name, file and entry, and maybe more.</summary>
        public void Register(params string[] words) => Tell("APE_ARCADE_RegisterGame", words);

        /// <summary>The dialogs run a command.</summary>
        public void Tell(string command, params string[] words)
        {
            _ = Page;
            Dialogs.Run(new ModCall(command, words));
        }

        /// <summary>
        /// Two games, "Ball" with all that one can have and "Dice" with no more than it needs, and two scenes.
        /// </summary>
        /// <returns>The stage itself.</returns>
        public ModStage Fill()
        {
            Register("Ball", "ball", "50:1", "Keep it up!", "graphics/ball.tga");
            Register("Dice", "dicegame", "60:2");
            Flow.Scenes.Add(new SeenScene(7, "The fall", "fall"));
            Flow.Scenes.Add(new SeenScene(12, "The rise", "rise"));
            return this;
        }

        /// <summary>The menu opens and shows the page. No game is played, unless a test says so before.</summary>
        /// <returns>The stage itself.</returns>
        public ModStage Open(int item = 0)
        {
            Page.Open(Desk);
            Page.Show(item);
            Frame();
            return this;
        }

        /// <summary>The program ends and starts again.</summary>
        public void Restart()
        {
            Board.Clear();
            (page, Dialogs) = (null, new ModCommands());
        }

        public void Frame()
        {
            Board.Frame(true);
            Page.Frame();
        }

        /// <summary>
        /// The player points at a column or a list, and leaves the pointer there. A list gets the keys; at a column
        /// whoever has the keys keeps them.
        /// </summary>
        public void PointAt(string name)
        {
            Control control = Control(name);
            Board.PointedAt = control.IsHidden || control.IsDim ? null : control;
            if (Board.PointedAt?.NeverHasKeys != true)
            {
                Board.WithKeys = Board.PointedAt;
            }

            Frame();
        }

        /// <summary>He points at nothing, so that nobody has the keys.</summary>
        public void PointAtNothing()
        {
            Board.PointedAt = null;
            Board.WithKeys = null;
            Frame();
        }

        /// <summary>He goes into a list and chooses a row, by its number from 0.</summary>
        public void Choose(string name, int row)
        {
            PointAt(name == "games" ? "Games" : "Scenes");
            PointAt(name);
            List(name).Chosen = row;
            List(name).HasChosen?.Invoke();
        }

        /// <summary>The same, and he clicks on it.</summary>
        public void Start(string name, int row)
        {
            Choose(name, row);
            Asked.Clear();
            List(name).Started();
        }

        public Control Control(string name) => Board.Controls.Single(one => NameOf(one) == name);

        public PickList List(string name) => (PickList)Control(name);

        /// <summary>What was asked since the last time, in one line: "sound okay.wav; close".</summary>
        public string Taken()
        {
            string all = string.Join("; ", Asked);
            Asked.Clear();
            return all;
        }

        /// <summary>What lies under the controls, from the back to the front.</summary>
        public string[] Under() => Paint(Page.PaintUnder);

        public string[] Over() => Paint(Page.PaintOver);

        public void Dispose()
        {
            if (Directory.Exists(Folder))
            {
                Directory.Delete(Folder, true);
            }

            if (File.Exists(Folder))
            {
                File.Delete(Folder);
            }
        }

        private static string NameOf(Control control) => control switch
        {
            null => "nobody",
            PushButton { Height: COLUMN_HEIGHT } column =>
                column.X < MIDDLE ? "Games" : column.X < RIGHT ? "Planets" : "Scenes",
            PickList list => list.X < MIDDLE ? "games" : "scenes",
            _ => "another",
        };

        private string[] Paint(Action<List<Cutout>> paint)
        {
            Painter.Forget();
            var to = new List<Cutout>();
            paint(to);
            return Painter.Read(to);
        }
    }
}
