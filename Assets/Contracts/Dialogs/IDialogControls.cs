namespace Overdue.Dialogs
{
    /// <summary>
    /// What dialogs put into the picture by commands, beside their windows: buttons, boxes of text and bars, single
    /// pictures and colours, and another picture for the pointer. Kept by the part Dialogs, one for the program, and
    /// asked by Play. What it makes is painted by <see cref="IDialogWindows"/>.
    /// </summary>
    public interface IDialogControls
    {
        /// <summary>
        /// Takes up the dialogs of a story, for which the commands are from now on. Nothing is left of what the one
        /// before had made, and the pointer has its own picture. Before the first story the commands do nothing.
        /// </summary>
        void Begin(IDialogsRun dialogs);

        /// <summary>
        /// The level is left: its controls are gone. Asked after <see cref="IDialogsRun.Leave"/>, whose entries can
        /// still make some. The picture of the pointer stays.
        /// </summary>
        void Leave();

        /// <summary>
        /// One frame: a pointer of several pictures goes on to the next. Asked in every frame, also while the game
        /// stands still.
        /// </summary>
        void Frame();
    }
}
