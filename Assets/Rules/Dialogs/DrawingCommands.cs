using System.Collections.Generic;
using System.Numerics;
using Overdue.Asking;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Dialogs
{
    /// <summary>
    /// The commands that draw for one frame, right under the window whose entry runs. Outside of a window's turn they
    /// draw nothing.
    /// </summary>
    internal sealed class DrawingCommands
    {
        private const int WORDS_OF_REGISTER = 2;
        private const int WORDS_OF_PICTURE = 3;

        private readonly IPainter painter;
        private readonly IDialogWindows windows;

        public DrawingCommands(IPainter painter, IDialogWindows windows)
        {
            this.painter = painter;
            this.windows = windows;
        }

        /// <summary>
        /// Answers a text for a picture: its path, so that it is good in every run of the program.
        /// </summary>
        public static void Register(IDialogsRun dialogs, ICall call)
        {
            string path = GamePath.Of(call.Text(1));
            if (call.Count >= WORDS_OF_REGISTER && path.Length > 0)
            {
                call.Answer(0, path);
            }
        }

        /// <summary>Draws a picture by its text.</summary>
        public void DrawPicture(IDialogsRun dialogs, ICall call)
        {
            string path = call.Text(0);
            if (call.Count >= WORDS_OF_PICTURE && path.Length > 0 && Under(dialogs) is List<Cutout> under)
            {
                int first = under.Count;
                painter.Picture(under, path, new Vector2(call.Whole(1), call.Whole(2)), null, Vector4.One);
                if (PlayedPictures.Has(path))
                {
                    Cutout.Free(under, first);
                }
            }
        }

        /// <summary>Draws a rectangle in one colour.</summary>
        public void Fill(IDialogsRun dialogs, ICall call)
        {
            if (call.Count >= FillWords.COUNT && Under(dialogs) is List<Cutout> under)
            {
                under.Add(FillWords.Paint(call));
            }
        }

        /// <summary>Draws a rectangle whose corners have different colours.</summary>
        public void Shade(IDialogsRun dialogs, ICall call)
        {
            if (call.Count >= ShadeWords.COUNT && Under(dialogs) is List<Cutout> under)
            {
                under.Add(ShadeWords.Paint(call));
            }
        }

        // Null when it is no window's turn.
        private List<Cutout> Under(IDialogsRun dialogs) =>
            dialogs.WindowInTurn is int window && window != 0 ? windows.Under(window) : null;
    }
}
