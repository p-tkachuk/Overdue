using System;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Timing;

namespace Overdue.Dialogs
{
    /// <summary>Carries out the commands that put controls and pictures over the windows.</summary>
    public sealed class DialogControls : IDialogControls
    {
        private readonly ControlCommands controls;
        private readonly PointerPictures pointer;

        // Null before the first story.
        private IDialogsRun dialogs;

        /// <param name="commands">The table of the commands of dialogs.</param>
        /// <param name="board">Gets the controls. Others can have theirs on it, too.</param>
        /// <param name="windows">Those that the drawings go under.</param>
        /// <param name="painter">The one with which windows and board paint.</param>
        public DialogControls(
            ICommands commands, IControlBoard board, IDialogWindows windows, IPainter painter, IGameFiles files,
            Clock clock)
        {
            controls = new ControlCommands(board, new ControlProperties(board, files));
            pointer = new PointerPictures(windows, clock);
            var drawing = new DrawingCommands(painter, windows);
            var animations = new AnimationCommands(painter);

            Add(commands, "CreateAPE2DControl", controls.Create);
            Add(commands, "ModifyAPE2DControl", controls.Modify);
            Add(commands, "RemoveAPE2DControl", controls.Remove);
            Add(commands, "RegisterPic", DrawingCommands.Register);
            Add(commands, "DrawPic", drawing.DrawPicture);
            Add(commands, "UI_FillRect", drawing.Fill);
            Add(commands, "DrawNiceRect", drawing.Shade);
            Add(commands, "FindTexture", animations.Find);
            Add(commands, "SetAnimFrame", animations.GoTo);
            Add(commands, "Set2DCursor", pointer.Set);
        }

        public void Begin(IDialogsRun dialogs)
        {
            Leave();
            pointer.Reset();
            this.dialogs = dialogs;
        }

        public void Leave() => controls.RemoveAll();

        public void Frame() => pointer.Frame();

        private void Add(ICommands commands, string name, Action<IDialogsRun, ICall> command) =>
            commands.Add(name, call =>
            {
                if (dialogs != null)
                {
                    command(dialogs, call);
                }
            });
    }
}
