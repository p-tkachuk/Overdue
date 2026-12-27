using System;
using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>Who gets a key in an open menu.</summary>
    internal sealed class MenuKeys
    {
        private readonly IControlBoard board;
        private readonly IMenuPanel users;
        private readonly QuestionBox box;
        private readonly MenuPages pages;
        private readonly MenuWalk walk;
        private Action<string> wanted;
        private bool isCaught;

        /// <param name="users">Null for the menu that has none.</param>
        public MenuKeys(IControlBoard board, IMenuPanel users, QuestionBox box, MenuPages pages, MenuWalk walk)
        {
            this.board = board;
            this.users = users;
            this.box = box;
            this.pages = pages;
            this.walk = walk;
        }

        /// <summary>
        /// Whether somebody wants the next key, or has got it since the last frame. Then it may be a button of the
        /// mouse that is still down.
        /// </summary>
        public bool AreCaught => wanted != null || isCaught;

        /// <summary>The next key is for him alone.</summary>
        public void Catch(Action<string> caught) => wanted = caught;

        /// <summary>The frame is over.</summary>
        public void EndFrame() => isCaught = false;

        public void Press(string key, HeldKeys held)
        {
            if (wanted != null)
            {
                Action<string> caught = wanted;
                (wanted, isCaught) = (null, true);
                caught(key);
            }
            else if (box.IsThere)
            {
                box.Press(key, held);
            }
            else if (!board.Offer(key, held) && !Takes(pages.Shown, key, held) && !Takes(users, key, held)
                && pages.Shown != null)
            {
                PressFree(key, held);
            }
        }

        public void Type(char letter)
        {
            if (!AreCaught && !box.IsThere)
            {
                board.Type(letter);
            }
        }

        private static bool Takes(IMenuPanel panel, string key, HeldKeys held) =>
            panel != null && panel.Press(key, held);

        // A key that nobody has taken, while a page is shown.
        private void PressFree(string key, HeldKeys held)
        {
            switch (key)
            {
                case "ESCAPE":
                    pages.GoOut();
                    break;
                case "PGDN":
                case "KP_PGDN":
                    pages.Turn(true);
                    break;
                case "PGUP":
                case "KP_PGUP":
                    pages.Turn(false);
                    break;
                default:
                    walk.Go(key, held);
                    break;
            }
        }
    }
}
