using System;
using Overdue.Flow;
using Overdue.Painting;
using Overdue.Stories;

namespace Overdue.Menus
{
    /// <summary>
    /// What the frame of the menus does for the pages in it. Kept by the frame, one for each time that a menu is open;
    /// asked by the pages of the parts Menus and Screens. In tests it is a list of what was asked.
    /// </summary>
    public interface IMenuDesk
    {
        /// <summary>The story that is played.</summary>
        Story Story { get; }

        /// <summary>
        /// Why the player could not save as the menu opened. <see cref="SaveHindrance.NoGame"/> also says that there is
        /// no game to go back to.
        /// </summary>
        SaveHindrance WhyNotSave { get; }

        /// <summary>
        /// Whether the game has been saved since the menu opened. Then nothing is lost when the player leaves it for
        /// another one, and nobody warns him. False when a menu opens. Set by the page that saves, read by each page
        /// that leads out of the game.
        /// </summary>
        bool HasSaved
        {
            get => false;
            set { }
        }

        /// <summary>
        /// Where all controls of the menu are. The frame has it work and paint, gives the keys to what the player
        /// points at, and shows its <see cref="Control.Help"/>.
        /// </summary>
        IControlBoard Board { get; }

        /// <summary>
        /// Leads from the page to the bar to which Tab with Shift leads from it, and the pointer with him. For a page
        /// from which another key leads there too.
        /// </summary>
        /// <returns>Whether it did. False leaves the key to the frame.</returns>
        bool GoToNextBar() => false;

        /// <summary>
        /// Says something in place of the help, for a while. With 0 seconds it takes back what was said, and the text
        /// does not count.
        /// </summary>
        void Say(string text, float seconds);

        /// <summary>
        /// Asks the player something in a box over everything. Until he has answered he does nothing else. Then
        /// <see cref="Answer.Chosen"/> is called, which may ask the next question.
        /// </summary>
        void Ask(Question question);

        /// <summary>
        /// The next key that goes down, one of the mouse too, is for nobody but the page that asks. Until then the
        /// controls do nothing.
        /// </summary>
        void Catch(Action<string> caught);

        /// <summary>
        /// Whether the user who plays has to stay the one he is, as the page holds changes to what is his that are not
        /// accepted yet. Set by the page, which takes it back itself, at the latest as it is hidden. Read by the panel
        /// of the users: all its controls are dim meanwhile, but for the button that ends the program.
        /// </summary>
        bool IsUserFixed
        {
            get => false;
            set { }
        }

        /// <summary>
        /// Closes the menu, without asking the page. The page is hidden at once, and the menu is gone when the bar of
        /// the page has ridden back.
        /// </summary>
        /// <param name="then">Is called when nothing of it is there any more; null for nothing.</param>
        void Close(Action then);
    }
}
