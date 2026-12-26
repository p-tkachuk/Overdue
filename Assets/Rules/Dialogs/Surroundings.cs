using Overdue.Asking;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Dialogs
{
    /// <summary>What the dialogs need of others, whichever story is played.</summary>
    internal sealed class Surroundings
    {
        public IGameFiles Files { get; set; }

        public ISettings Settings { get; set; }

        public IConsole Console { get; set; }

        /// <summary>The commands of dialogs.</summary>
        public ICommands Commands { get; set; }

        public IActing Acting { get; set; }

        public Dice Dice { get; set; }

        public Clock Clock { get; set; }

        public Holds Holds { get; set; }

        public Pointer Pointer { get; set; }

        public Choices Choices { get; set; }

        public LogOnce Log { get; set; }
    }
}
