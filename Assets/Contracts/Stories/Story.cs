using System.Collections.Generic;

namespace Overdue.Stories
{
    /// <summary>
    /// All that lasts from level to level, from a new game or a loaded save on. Held by Play; written by the parts whose
    /// share it has, read by everybody.
    /// </summary>
    public sealed class Story
    {
        /// <summary>How long it has been played, in milliseconds of the game's time.</summary>
        public long Played { get; set; }

        /// <summary>The blocks of a save that no part understands, written back as they were.</summary>
        public IList<byte[]> Unread { get; } = new List<byte[]>();
    }
}
