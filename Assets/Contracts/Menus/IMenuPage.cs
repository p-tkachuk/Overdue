using System;
using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// What the player opens with one of the bars of the menus. The part Menus keeps those of the main menu, the part
    /// Screens those of the party; asked by the frame of the menus, to which Play hands them in the order of their
    /// bars.
    /// </summary>
    public interface IMenuPage : IMenuPanel
    {
        /// <summary>What its bar is called now.</summary>
        string Name { get; }

        /// <summary>What the line of help says while the player points at its bar.</summary>
        string Help { get; }

        /// <summary>
        /// Whether it can be opened now, asked behind <see cref="IMenuPanel.Open"/>. If not its bar is dim, and no key
        /// and no line opens it.
        /// </summary>
        bool CanOpen { get; }

        /// <summary>
        /// Whether it needs the place at the lower left, where the frame else paints a picture. Asked as it is shown.
        /// </summary>
        bool HidesFoot => false;

        /// <summary>
        /// Whether Tab leads past the page where it would come in at <see cref="IMenuPanel.First"/> or
        /// <see cref="IMenuPanel.Last"/> and that is null. If not, it leads nowhere then.
        /// </summary>
        bool LetsPass => false;

        /// <summary>
        /// The player wants to go away from the page while it is shown. Not asked when it asked for the way out itself,
        /// with <see cref="IMenuDesk.Close"/>.
        /// </summary>
        /// <param name="closes">Whether the whole menu closes. Else another page is wanted.</param>
        /// <param name="go">
        /// Goes there. A page that asks the player something first calls it when he has agreed, or never.
        /// </param>
        /// <returns>Whether he can go at once. Then <paramref name="go"/> is not called.</returns>
        bool MayLeave(bool closes, Action go);

        /// <summary>
        /// One frame, whether it is shown or not and also while no menu is open, for what goes on behind it. Before
        /// <see cref="IMenuPanel.Frame"/>.
        /// </summary>
        void GoOn()
        {
        }
    }

    /// <summary>
    /// A part of a menu with controls of its own: a page, or the panel of the users, which stands beside every page of
    /// the main menu. Kept and asked as <see cref="IMenuPage"/>. It is one object for the program, and may remember
    /// what the player chose in it.
    /// </summary>
    public interface IMenuPanel
    {
        /// <summary>
        /// The menu it belongs to opens. For each page of the menu, whether it will be shown or not.
        /// </summary>
        /// <param name="desk">What it asks from now on.</param>
        void Open(IMenuDesk desk);

        /// <summary>It is shown from now on, and puts its controls on <see cref="IMenuDesk.Board"/>.</summary>
        /// <param name="item">
        /// Which of its parts the line that opened the menu wants, from 1; 0 for none in particular.
        /// </param>
        void Show(int item);

        /// <summary>
        /// It is no longer shown, and takes its controls away. Asked behind each <see cref="Show"/>, also as the menu
        /// closes.
        /// </summary>
        void Hide();

        /// <summary>
        /// The menu has closed. For each page of the menu, whether it was shown or not, and behind <see cref="Hide"/>
        /// of the one that was. Until the next <see cref="Open"/> it is asked for nothing but
        /// <see cref="IMenuPage.GoOn"/>.
        /// </summary>
        void Close()
        {
        }

        /// <summary>
        /// The control that has the keys when the player comes in with Tab; null when there is none. He goes out where
        /// <see cref="Ways.Next"/> or <see cref="Ways.Before"/> of a control leads nowhere. In the panel of the users
        /// it is <see cref="Ways.Before"/> of all others: by that the frame tells them from the controls of a page.
        /// </summary>
        Control First { get; }

        /// <summary>The same with Tab and Shift.</summary>
        Control Last { get; }

        /// <summary>
        /// One frame while it is shown, behind that of its controls. Also while the player is asked something.
        /// </summary>
        void Frame();

        /// <summary>A key goes down that the control with the keys does not go by.</summary>
        /// <returns>Whether it is for the panel. If not, others get it.</returns>
        bool Press(string key, HeldKeys held);

        /// <summary>Adds what lies under the controls.</summary>
        void PaintUnder(List<Cutout> to);

        /// <summary>Adds what lies over them.</summary>
        void PaintOver(List<Cutout> to);
    }
}
