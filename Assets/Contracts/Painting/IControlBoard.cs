using System.Collections.Generic;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>
    /// The controls that lie over each other on one screen: it paints them, and has the player work them. Made by Play,
    /// one for the dialogs and one for each other part that has buttons of this kind. Used by one thread.
    /// </summary>
    public interface IControlBoard
    {
        /// <summary>
        /// What the scroll bars look like; null, as at first, for those that dialogs have.
        /// </summary>
        BarLook Bars { get; set; }

        /// <summary>Puts a control on it, under all that are there. One that is there already stays as it is.</summary>
        void Add(Control control);

        /// <summary>
        /// Takes a control away. Nobody points at it or works it any more, and it has no keys. Nothing happens when it
        /// is not there.
        /// </summary>
        void Remove(Control control);

        /// <summary>Takes all away.</summary>
        void Clear();

        /// <summary>
        /// Adds a text below the lines of a box, whether the box is on the board or not. The text is broken into lines
        /// that fit the box as it is at this moment.
        /// </summary>
        void Write(TextBox box, string text);

        /// <summary>The control that the player pointed at in the last <see cref="Frame"/>; null for none.</summary>
        Control PointedAt { get; }

        /// <summary>
        /// The control that has the keys; null for none. Whoever shows a control can give them to it, and take them
        /// away with null. For one that is not on the board, or <see cref="Control.IsHidden"/>, or
        /// <see cref="Control.NeverHasKeys"/>, or a <see cref="ProgressBar"/>, it is as with null.
        /// </summary>
        Control WithKeys { get; set; }

        /// <summary>
        /// One frame: the player points, clicks, lets go and drags. What a click asks for runs at once. Asked in every
        /// frame, also while something covers the controls, as it has to know which button was down before.
        /// </summary>
        /// <param name="isPointers">
        /// Whether the pointer is for them. If not, the player points at none and does nothing with them.
        /// </param>
        void Frame(bool isPointers);

        /// <summary>
        /// A key goes down, by its name as <c>IKeys</c> has it.
        /// </summary>
        /// <returns>
        /// Whether a control has the keys. Then the key is for nobody else, whether the control does something with it
        /// or not.
        /// </returns>
        bool Press(string key);

        /// <summary>
        /// The player types a letter. What is no letter, such as going back, comes only by <see cref="Press"/>. The
        /// key that types it comes there as well.
        /// </summary>
        /// <returns>Whether a control has the keys, as with <see cref="Press"/>.</returns>
        bool Type(char letter);

        /// <summary>Adds all controls.</summary>
        void Paint(List<Cutout> to);
    }
}
