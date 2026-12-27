using System;
using Overdue.Asking;

namespace Overdue.Play
{
    /// <summary>
    /// The table of the commands of the dialogs, for the one who adds those that draw: it notes whether dialogs draw
    /// something with them. That is how the small games are made that a story has.
    /// </summary>
    internal sealed class DrawingWatch : ICommands
    {
        private static readonly string[] DRAWING = { "drawpic", "ui_fillrect", "drawnicerect" };

        private readonly ICommands commands;

        public DrawingWatch(ICommands commands)
        {
            this.commands = commands;
        }

        /// <summary>Whether something has been drawn since the last frame of the dialogs began.</summary>
        public bool HasDrawn { get; private set; }

        /// <summary>A frame of the dialogs begins.</summary>
        public void Frame() => HasDrawn = false;

        public void Add(string name, Action<ICall> command)
        {
            if (Array.IndexOf(DRAWING, name.ToLowerInvariant()) < 0)
            {
                commands.Add(name, command);
                return;
            }

            commands.Add(
                name,
                call =>
                {
                    HasDrawn = true;
                    command(call);
                });
        }

        public bool Has(string name) => commands.Has(name);

        public bool Run(ICall call) => commands.Run(call);
    }
}
