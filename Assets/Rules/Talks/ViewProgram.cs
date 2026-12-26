using Overdue.Holding;
using Overdue.Leading;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Talks
{
    /// <summary>
    /// What of the program the view of a talk goes by, and writes into. It is the same for all levels.
    /// </summary>
    internal sealed class ViewProgram
    {
        public ViewProgram(Clock clock, Holds holds, Views views, Pointer pointer, ILens lens)
        {
            Clock = clock;
            Holds = holds;
            Views = views;
            Pointer = pointer;
            Lens = lens;
        }

        public Clock Clock { get; }

        public Holds Holds { get; }

        public Views Views { get; }

        public Pointer Pointer { get; }

        /// <summary>The angle of view, which this view shares with the walking one.</summary>
        public ILens Lens { get; }
    }
}
