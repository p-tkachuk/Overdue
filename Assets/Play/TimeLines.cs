using Overdue.Asking;
using Overdue.Basics;
using Overdue.Timing;

namespace Overdue.Play
{
    /// <summary>
    /// The console's line that has the game's time run faster or slower. Scripts send it for a while, and so does a key
    /// that the player holds. Each has a rate of its own, and the time runs by both.
    /// </summary>
    internal static class TimeLines
    {
        private const string LINE = "timescale";

        // The second word of the key's line.
        private const string OF_ALL = "*";

        public static void Add(ICommands commands, Clock clock)
        {
            float ofAll = 1f, ofGame = 1f;
            commands.Add(LINE, call =>
            {
                if (call.Count == 0)
                {
                    return;
                }

                float rate = (float)LeadingNumber.Of(call.Text(0));
                if (rate <= 0f)
                {
                    rate = 1f;
                }

                if (call.Count > 1 && call.Text(1) == OF_ALL)
                {
                    ofAll = rate;
                }
                else
                {
                    ofGame = rate;
                }

                clock.Rate = ofAll * ofGame;
            });
        }
    }
}
