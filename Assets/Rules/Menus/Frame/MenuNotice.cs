namespace Overdue.Menus
{
    /// <summary>A text that stands in the line of help for a while.</summary>
    internal sealed class MenuNotice
    {
        private float seconds;
        private float passed;

        public bool IsThere { get; private set; }

        /// <summary>Null and empty for a line without a text.</summary>
        public string Text { get; private set; }

        public void Begin(string text, float forSeconds) =>
            (IsThere, Text, seconds, passed) = (true, text, forSeconds, 0f);

        public void End() => IsThere = false;

        /// <returns>Whether its time is over in this frame.</returns>
        public bool Frame(float frameSeconds)
        {
            passed += frameSeconds;
            if (!IsThere || passed < seconds)
            {
                return false;
            }

            End();
            return true;
        }
    }
}
