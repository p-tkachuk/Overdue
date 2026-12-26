using System.Collections.Generic;
using System.Linq;

namespace Overdue.Stories
{
    /// <summary>
    /// The party's bugs and the petals that feed them. Written by the part MysTech, and by Saves through it; read by
    /// Screens and the debug menu. New, it is that of a new game: empty.
    /// </summary>
    public sealed class BugBox
    {
        /// <summary>How many bugs of each kind it has room for.</summary>
        public const int PLACES = 8;

        /// <summary>What a petal is called among the things that the party carries.</summary>
        public const string PETAL = "Lifeflower Petal";

        private readonly List<BoxedBug>[] kinds =
            Enumerable.Range(0, Bug.KINDS).Select(_ => new List<BoxedBug>()).ToArray();

        /// <summary>
        /// The number of petals that the box shows and that a save has with it. The petals themselves are things that
        /// the party carries: after one is picked or eaten, the two agree.
        /// </summary>
        public int Petals { get; set; }

        /// <summary>The bugs of a kind in the order of the box, also those that sit in devices.</summary>
        public IList<BoxedBug> Of(int kind) => kinds[kind];
    }

    /// <summary>A bug of the box. It stays the same object when it grows.</summary>
    public sealed class BoxedBug
    {
        public BoxedBug(Bug bug, int device = 0)
        {
            Bug = bug;
            Device = device;
        }

        public Bug Bug { get; set; }

        /// <summary>
        /// The device that it sits in, by the <see cref="OwnValue.Whole"/> of the device's
        /// <see cref="OwnValue.INSIDE"/>; 0 for none. When the party has no device of this number any more, the bug is
        /// free too: who sells a device keeps the bugs.
        /// </summary>
        public int Device { get; set; }
    }
}
