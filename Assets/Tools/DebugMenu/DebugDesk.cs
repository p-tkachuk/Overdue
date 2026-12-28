namespace Overdue.Tools.DebugMenu
{
    /// <summary>
    /// What the pages of the menu and their panels share: the story that they show and change, and what came of the last
    /// change.
    /// </summary>
    internal sealed class DebugDesk
    {
        // How long it stays before the hint of the control under the pointer shows again.
        private const float REPORT_SECONDS = 4f;

        private float reportLeft;
        private bool isStale;

        /// <summary>Null while the menu is closed.</summary>
        public PlayedStory Play { get; private set; }

        /// <summary>Why the last change was not made, or else what it did; null for nothing to tell.</summary>
        public string Report { get; private set; }

        public bool IsProblem { get; private set; }

        /// <param name="play">Null when the menu closes.</param>
        public void Begin(PlayedStory play)
        {
            Play = play;
            Report = null;
            isStale = true;
        }

        /// <summary>Has the page shown anew, for a change of what is chosen on it.</summary>
        public void Invalidate() => isStale = true;

        /// <summary>Tells what came of a change.</summary>
        /// <param name="problem">Why it was not made; null when it was.</param>
        /// <param name="done">What it did; null for one that can be seen.</param>
        public void Do(string problem, string done)
        {
            Report = problem ?? done;
            IsProblem = problem != null;
            reportLeft = REPORT_SECONDS;
            isStale = true;
        }

        /// <summary>Whether the page has to be shown anew. It says so once.</summary>
        public bool TakeStale()
        {
            bool wasStale = isStale;
            isStale = false;
            return wasStale;
        }

        public void Pass(float seconds)
        {
            reportLeft -= seconds;
            if (reportLeft <= 0f)
            {
                Report = null;
            }
        }
    }
}
