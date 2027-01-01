using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>
    /// Leads to another map as the leader comes in. He often arrives in one that leads back, and has to leave it first.
    /// </summary>
    internal sealed class Exit : WalkInZone
    {
        private const string MAP = "map";
        private const string START = "target";

        // What the game asks for when the map names no start. No start is called that, so he comes in at the first one
        // of the next map, and not at the one without a name, as with a line of the console that names none.
        private const string NO_START = "(null)";

        private readonly string map;
        private readonly string start;

        public Exit(Entity entity, Surroundings around)
            : base(entity, around, pause: 1)
        {
            map = Wording.TextOf(entity, MAP);
            string named = Wording.TextOf(entity, START);
            start = named.Length > 0 ? named : NO_START;
        }

        protected override bool HasSense => map.Length > 0;

        protected override bool HeedsWhoBeginsInIt => true;

        protected override void GoOff() => Around.Requests.Go(map, start);
    }
}
