using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>
    /// The six bars at the left of an open menu: one for the other menu, one for each page, and one that leads out. It
    /// knows which of them the player cannot use, and which one is next to which.
    /// </summary>
    internal sealed class MenuBars
    {
        private const string FONT = "_standardthin", EXIT_HELP = "CloseTheMenuSystem";

        private const int LEFT = 58, TOP = 43, WIDTH = 97, HEIGHT = 16;

        // The settings that the player can choose without putting them to use, each with the variable that is in use.
        private static readonly IReadOnlyList<(string Chosen, string Used)> WAITING = new[]
        {
            ("u_gl_mode", "gl_mode"), ("u_vid_fullscreen", "vid_fullscreen"),
        };

        private readonly MenuKind kind;
        private readonly MenuTools tools;
        private readonly bool isInGame;
        private readonly PushButton[] pages;
        private readonly PushButton[] all;
        private readonly bool[] canOpen;

        /// <summary>Puts them on the board, without their texts yet.</summary>
        public MenuBars(MenuKind kind, MenuTools tools, bool isInGame)
        {
            this.kind = kind;
            this.tools = tools;
            this.isInGame = isInGame;
            int count = kind.Pages.Count;
            all = Enumerable.Range(0, count + 2).Select(Make).ToArray();
            pages = all.Skip(1).Take(count).ToArray();
            canOpen = new bool[count];
            Lead();
            Array.ForEach(all, tools.Board.Add);
        }

        public PushButton Other => all[0];

        public PushButton Exit => all[^1];

        /// <summary>Those of the pages, in their order.</summary>
        public IReadOnlyList<PushButton> Pages => pages;

        /// <summary>Gives them their texts, and has those dim whose pages cannot be opened now.</summary>
        public void Name()
        {
            (Other.Text, Other.Help) = (tools.Texts.Text(kind.OtherText), tools.Texts.Text(kind.OtherHelp));
            (Exit.Text, Exit.Help) = (tools.Texts.Text(kind.ExitText), tools.Texts.Text(EXIT_HELP));
            for (int page = 0; page < pages.Length; page++)
            {
                IMenuPage named = kind.Pages[page];
                (pages[page].Text, pages[page].Help) = (named.Name, named.Help);
                canOpen[page] = named.CanOpen;
                pages[page].IsDim = !canOpen[page];
            }

            Exit.IsDim = kind.IsMain && !isInGame;
            CheckOther();
        }

        /// <summary>Has the bar of the shown page dim, and no longer that of the page before it.</summary>
        public void Show(int shown)
        {
            for (int page = 0; page < pages.Length; page++)
            {
                pages[page].IsDim = page == shown || !canOpen[page];
            }
        }

        /// <summary>Looks up whether the player can go to the other menu now.</summary>
        public void CheckOther() => Other.IsDim = kind.IsMain && (!isInGame || IsSettingWaiting());

        public bool Has(Control control) => Array.IndexOf(all, control) >= 0;

        /// <summary>
        /// The bar that comes next for the keys: that of the first page below that can be opened, or else that of the
        /// other menu; null when neither can be used.
        /// </summary>
        public PushButton After(int page) =>
            pages.Skip(page + 1).FirstOrDefault(bar => !bar.IsDim) ?? (Other.IsDim ? null : Other);

        /// <summary>
        /// The number of the next page below or above that can be opened, around the end; less than 0 for none.
        /// </summary>
        public int PageBeside(int page, bool isBelow)
        {
            for (int off = 1; off < pages.Length; off++)
            {
                int beside = (page + (isBelow ? off : pages.Length - off)) % pages.Length;
                if (!pages[beside].IsDim)
                {
                    return beside;
                }
            }

            return -1;
        }

        private static PushButton Make(int row) => new PushButton(LEFT, TOP + row * HEIGHT)
        {
            Width = WIDTH,
            Height = HEIGHT,
            Font = FONT,
            Picture = MenuTools.PathOf("fs_bar"),
            BrightPicture = MenuTools.PathOf("fs_barmo"),
            PressedPicture = MenuTools.PathOf("fs_barhi"),
            DimPicture = MenuTools.PathOf("fs_bardk"),
        };

        // Round in a ring, but from the other menu down past the first page.
        private void Lead()
        {
            for (int row = 0; row < all.Length; row++)
            {
                PushButton above = all[(row + all.Length - 1) % all.Length];
                PushButton below = row == 0 ? pages[1] : all[(row + 1) % all.Length];
                all[row].Ways = new Ways { Up = above, Left = above, Down = below, Right = below };
            }
        }

        private bool IsSettingWaiting() =>
            WAITING.Any(one => tools.Settings.Number(one.Chosen) != tools.Settings.Number(one.Used));
    }
}
