using Overdue.Asking;
using Overdue.Chance;
using Overdue.Dialogs;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Makes what is tested. This is the only file of the tests that knows the names of the classes.</summary>
    internal static class WindowsUnderTest
    {
        public static IPainter Painter(IKept<Picture> pictures, Dice dice) => new Painter(pictures, dice);

        public static IControlBoard Board(IPainter painter, Pointer pointer, Clock clock) =>
            new ControlBoard(painter, pointer, clock);

        public static IDialogWindows Windows(
            IPainter painter, ISettings settings, Holds holds, Pointer pointer, IControlBoard board) =>
            new DialogWindows(painter, settings, holds, pointer, board);

        public static IDialogControls Controls(
            ICommands commands, IControlBoard board, IDialogWindows windows, IPainter painter, IGameFiles files,
            Clock clock) =>
            new DialogControls(commands, board, windows, painter, files, clock);
    }
}
