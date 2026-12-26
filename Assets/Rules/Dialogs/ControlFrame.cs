using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Dialogs
{
    /// <summary>The box behind and round a bar of progress and a box of text.</summary>
    internal static class ControlFrame
    {
        // It begins one before the control, and is so much larger.
        private const int WIDER = 3;
        private const int HIGHER = 2;

        private static readonly EdgedBox BOX =
            new EdgedBox(ControlColors.Of(107, 165, 107, 255), ControlColors.Of(0, 48, 63, 191));

        /// <param name="height">How high the control is painted.</param>
        public static void Paint(List<Cutout> to, Control control, int height) =>
            BOX.Paint(to, control.X - 1, control.Y - 1, control.Width + WIDER, height + HIGHER);
    }
}
