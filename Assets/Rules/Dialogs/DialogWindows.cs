using System.Collections.Generic;
using System.Numerics;
using Overdue.Holding;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Shows the open windows and the controls over them, and hands on what the player does with the windows.
    /// </summary>
    public sealed class DialogWindows : IDialogWindows
    {
        private const string SUBTITLES = "subtitles";
        private const string USUAL_POINTER = "graphics/mouse_cursor";
        private const int LEFT_BUTTON = 1;

        private const WindowTraits TAKES_NOTHING = WindowTraits.Aside | WindowTraits.Subtitle;

        private readonly IPainter painter;
        private readonly ISettings settings;
        private readonly Holds holds;
        private readonly Pointer pointer;
        private readonly IControlBoard board;
        private readonly WindowPainter windowPainter;
        private readonly BodyAppearance appearance = new BodyAppearance();
        private readonly WindowPointing pointing = new WindowPointing();

        // The windows as they were painted last, by their places.
        private readonly List<SeenWindow> seen = new List<SeenWindow>();

        // What others have painted under windows since they were painted last, by the windows' numbers.
        private readonly Dictionary<int, List<Cutout>> under = new Dictionary<int, List<Cutout>>();

        // Both null before the first story.
        private Story story;
        private IDialogsRun dialogs;

        // Whether a window that was open when they were painted last wants the pointer.
        private bool wantsPointer;
        private bool wasDown;

        public DialogWindows(
            IPainter painter, ISettings settings, Holds holds, Pointer pointer, IControlBoard board)
        {
            this.painter = painter;
            this.settings = settings;
            this.holds = holds;
            this.pointer = pointer;
            this.board = board;
            windowPainter = new WindowPainter(painter);
        }

        public string PointerPicture { get; set; }

        // A battle and a scene leave the pointer to the windows and the controls, and a menu and a tool do not.
        private bool IsPointerLeft => holds.Of(Things.Pointer) < Holder.Menu;

        // Whether somebody has taken it, be it the windows themselves, and leaves it to them.
        private bool IsPointerShown => IsPointerLeft && holds.Of(Things.Pointer) != Holder.Walking;

        private bool WantsPointer => wantsPointer || board.PointedAt != null;

        public void Begin(Story story, IDialogsRun dialogs)
        {
            this.story = story;
            this.dialogs = dialogs;
            wantsPointer = false;
            seen.Clear();
            ForgetUnder();
            pointing.Forget();
            appearance.Forget();
        }

        public void Frame()
        {
            board.Frame(IsPointerLeft);
            bool isDown = (pointer.Buttons & LEFT_BUTTON) != 0;
            bool isClick = isDown && !wasDown;
            wasDown = isDown;
            if (!wantsPointer || !IsPointerShown)
            {
                pointing.Forget();
                return;
            }

            pointing.Find(seen, pointer.Place);
            if (isClick && pointing.Window != null && !HasOpenedAnew(pointing.Window.Page))
            {
                Click(pointing.Window);
            }
        }

        public List<Cutout> Under(int window)
        {
            if (!under.TryGetValue(window, out List<Cutout> cutouts))
            {
                cutouts = new List<Cutout>();
                under.Add(window, cutouts);
            }

            return cutouts;
        }

        public void Paint(List<Cutout> to)
        {
            if (dialogs == null)
            {
                return;
            }

            LayOut();
            foreach (SeenWindow window in seen)
            {
                if (!pointing.IsAt(window.Page))
                {
                    Paint(to, window, null);
                }
            }

            // The one that he points at lies over the others.
            if (seen.Find(window => pointing.IsAt(window.Page)) is SeenWindow top)
            {
                Paint(to, top, pointing.Choice);
            }

            ForgetUnder();
            board.Paint(to);
            if (WantsPointer)
            {
                holds.Take(Holder.Talk, Things.Pointer);
            }
            else
            {
                holds.LetGo(Holder.Talk, Things.Pointer);
            }
        }

        public void PaintPointer(List<Cutout> to)
        {
            int first = to.Count;
            if (WantsPointer && IsPointerShown
                && (string.IsNullOrEmpty(PointerPicture) || !PaintPointer(to, PointerPicture)))
            {
                PaintPointer(to, USUAL_POINTER);
            }

            Cutout.Free(to, first);
        }

        // Finds out which windows are open now, and where all in them stands.
        private void LayOut()
        {
            seen.Clear();
            wantsPointer = false;
            bool hasSubtitles = settings.Number(SUBTITLES) != 0f;
            foreach (WindowPage page in dialogs.Pages())
            {
                wantsPointer |= (page.Traits & TAKES_NOTHING) == 0;
                bool isShown = hasSubtitles || (page.Traits & WindowTraits.Subtitle) == 0;
                if (isShown && windowPainter.FontOf(page) is IFont font)
                {
                    seen.Add(new SeenWindow(
                        page, new WindowLayout(page, font), appearance.IsComplete(page, story.Played)));
                }
            }
        }

        private void Paint(List<Cutout> to, SeenWindow window, int? choice)
        {
            if (under.TryGetValue(window.Page.Window, out List<Cutout> below))
            {
                to.AddRange(below);
            }

            int? letters = window.IsComplete
                ? (int?)null : BodyAppearance.LettersAt(window.Page, story.Played);
            windowPainter.Paint(to, window.Page, window.Layout, letters, choice);
        }

        // The lists stay, as most windows that have something painted under them have it in every frame.
        private void ForgetUnder()
        {
            foreach (List<Cutout> cutouts in under.Values)
            {
                cutouts.Clear();
            }
        }

        // A button can have closed the window with the same click, and opened it again. Nobody has seen that one yet.
        private bool HasOpenedAnew(WindowPage page)
        {
            int place = story.Open.Find(page.Window);
            return place >= 0 && story.Open.Windows[place].Opened != page.Opened;
        }

        private bool PaintPointer(List<Cutout> to, string picture) =>
            painter.Picture(to, picture, pointer.Place, null, Vector4.One);

        // It goes by what the player saw. What it asks for can close windows and open others, so nothing may follow.
        private void Click(SeenWindow window)
        {
            if (!window.IsComplete)
            {
                appearance.Complete(window.Page);
            }
            else if (window.Page.Choices.Count == 0)
            {
                dialogs.GoOn(window.Page.Window);
            }
            else if (pointing.Choice is int choice)
            {
                dialogs.Choose(window.Page.Window, choice);
            }
        }
    }
}
