using System.Collections.Generic;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Dialogs
{
    /// <summary>
    /// The windows of the dialogs as the player sees and uses them: what they look like, and what he chooses in them
    /// with the pointer. The controls that dialogs make lie over them, and are painted and worked with them. Kept by
    /// the part Dialogs, one for the program; asked by Play. In a frame Play asks for <see cref="Frame"/> first, then
    /// for that of <see cref="IDialogsRun"/>, and paints at the end.
    /// </summary>
    public interface IDialogWindows
    {
        /// <summary>
        /// The path of a picture that the pointer has instead of its own; null or empty for its own. Written by
        /// whoever changes the pointer.
        /// </summary>
        string PointerPicture { get; set; }

        /// <summary>
        /// Takes up the dialogs of a story. What was known about the windows of the one before is forgotten. The
        /// controls are not touched.
        /// </summary>
        void Begin(Story story, IDialogsRun dialogs);

        /// <summary>
        /// The player points and clicks, first in the controls and then in the windows: there a click can choose, go on
        /// or show the whole text at once. Asked in every frame, also while something covers the windows, as it has to
        /// know which button was down before.
        /// </summary>
        void Frame();

        /// <summary>
        /// What is to be seen right under a window, for whoever paints something there: over the windows that lie
        /// under it, and under its own box and pictures. It is there for the next <see cref="Paint"/> alone, and only
        /// if the window is painted then.
        /// </summary>
        /// <param name="window">The number of the window.</param>
        List<Cutout> Under(int window);

        /// <summary>
        /// Adds all open windows and over them the controls, and takes the pointer for them
        /// (<see cref="Holding.Holder.Talk"/>) or lets go of it. Asked in each frame in which they are to be seen.
        /// </summary>
        void Paint(List<Cutout> to);

        /// <summary>
        /// Adds the pointer while the windows or the controls have it. Apart from them, as it lies over all else that
        /// is flat.
        /// </summary>
        void PaintPointer(List<Cutout> to);
    }
}
