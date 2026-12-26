using Overdue.Chance;
using Overdue.Dialogs;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Makes what is tested. This is the only file of the tests that knows the names of the classes.</summary>
    internal static class WindowsUnderTest
    {
        public static IPainter Painter(IKept<Picture> pictures, Dice dice) => new Painter(pictures, dice);

        public static IDialogWindows Windows(IPainter painter, ISettings settings, Holds holds, Pointer pointer) =>
            new DialogWindows(painter, settings, holds, pointer);
    }
}
