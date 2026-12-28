using Overdue.Stories;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>What is chosen on the page of MysTech.</summary>
    internal sealed class MystechChoice
    {
        /// <summary>Null when the party has none.</summary>
        public OwnedDevice Device { get; set; }

        /// <summary>The bug of the box that goes where the next click is; null for none.</summary>
        public BoxedBug Bug { get; set; }
    }
}
