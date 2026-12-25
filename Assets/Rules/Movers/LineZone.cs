using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Runs a line of the console as the leader comes in.</summary>
    internal sealed class LineZone : WalkInZone
    {
        private const string LINE = "command";
        private const string WAIT = "wait";
        private const double USUAL_WAIT = 0.1;

        private readonly string line;

        public LineZone(Entity entity, Surroundings around)
            : base(entity, around, Pace.Ticks(Wording.NumberOf(entity, WAIT, USUAL_WAIT))) =>
            line = Wording.TextOf(entity, LINE);

        protected override bool HasSense => line.Length > 0;

        protected override void GoOff() => Around.Requests.RunLine(line);
    }
}
