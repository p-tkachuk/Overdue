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

        private readonly string map;
        private readonly string start;

        public Exit(Entity entity, Surroundings around)
            : base(entity, around, pause: 1)
        {
            map = Wording.TextOf(entity, MAP);
            start = Wording.TextOf(entity, START);
        }

        protected override bool HasSense => map.Length > 0;

        protected override bool HeedsWhoBeginsInIt => true;

        protected override void GoOff() => Around.Requests.Go(map, start);
    }
}
