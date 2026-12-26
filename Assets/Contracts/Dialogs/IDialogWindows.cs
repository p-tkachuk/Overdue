using System.Collections.Generic;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Dialogs
{
    /// <summary>
    /// The windows of the dialogs as the player sees and uses them: what they look like, and what he chooses in them
    /// with the pointer. Kept by the part Dialogs, one for the program; asked by Play. In a frame Play asks for
    /// <see cref="Frame"/> first, then for that of <see cref="IDialogsRun"/>, and paints at the end.
    /// </summary>
    public interface IDialogWindows
    {
        /// <summary>
        /// The path of a picture that the pointer has instead of its own; null or empty for its own. Written by
        /// whoever changes the pointer.
        /// </summary>
        string PointerPicture { get; set; }

        /// <summary>
        /// Takes up the dialogs of a story. What was known about the windows of the one before is forgotten.
        /// </summary>
        void Begin(Story story, IDialogsRun dialogs);

        /// <summary>
        /// The player points and clicks: a click can choose, go on or show the whole text at once. Asked in every
        /// frame, also while something covers the windows, as it has to know which button was down before.
        /// </summary>
        void Frame();

        /// <summary>
        /// Adds all open windows, and takes the pointer for them (<see cref="Holding.Holder.Talk"/>) or lets go of
        /// it. Asked in each frame in which they are to be seen.
        /// </summary>
        void Paint(List<Cutout> to);

        /// <summary>
        /// Adds the pointer while the windows have it. Apart from them, as it lies over all else that is flat.
        /// </summary>
        void PaintPointer(List<Cutout> to);
    }
}
