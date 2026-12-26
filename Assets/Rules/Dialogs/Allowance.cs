namespace Overdue.Dialogs
{
    /// <summary>
    /// How much may still run in this frame, so that the game does not hang when a dialog runs in circles. When it is
    /// used up nothing runs until the next frame.
    /// </summary>
    internal sealed class Allowance
    {
        // The rounds of loops, the jumps and the entries of a frame, and how many entries can run within one another.
        private const int MOST_STEPS = 50_000;
        private const int DEEPEST = 50;

        private readonly LogOnce log;
        private int steps;
        private int depth;

        public Allowance(LogOnce log)
        {
            this.log = log;
        }

        public bool IsUsedUp { get; private set; }

        /// <summary>Begins anew with a frame.</summary>
        public void Renew()
        {
            steps = 0;
            IsUsedUp = false;
        }

        /// <summary>
        /// Asked before an entry runs. After it, and only if it may, <see cref="Leave"/> has to be asked.
        /// </summary>
        /// <param name="entry">Its number, for the log.</param>
        /// <returns>Whether it may.</returns>
        public bool TryEnter(int entry)
        {
            if (depth >= DEEPEST)
            {
                UseUp(entry);
            }

            if (!TryStep(entry))
            {
                return false;
            }

            depth++;
            return true;
        }

        public void Leave() => depth--;

        /// <summary>Asked before one more round or jump.</summary>
        public bool TryStep(int entry)
        {
            if (!IsUsedUp && ++steps > MOST_STEPS)
            {
                UseUp(entry);
            }

            return !IsUsedUp;
        }

        private void UseUp(int entry)
        {
            if (!IsUsedUp)
            {
                IsUsedUp = true;
                log.Say($"The dialogs run in circles at the entry {entry}, and are stopped until the next frame.");
            }
        }
    }
}
