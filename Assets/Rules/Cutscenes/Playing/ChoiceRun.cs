namespace Overdue.Cutscenes
{
    /// <summary>A path that names an actor, while it is played.</summary>
    internal sealed class ChoiceRun
    {
        /// <summary>The number for nobody.</summary>
        public const int NOBODY = CutsceneLimits.ACTORS;

        private readonly Timeline<int> path;

        /// <summary>The index of the node to come.</summary>
        private int next;
        private int chosen = NOBODY;

        public ChoiceRun(Timeline<int> path)
        {
            this.path = path;
        }

        /// <summary>The actor named now; null for nobody.</summary>
        public int? Actor => chosen >= 0 && chosen < CutsceneLimits.ACTORS ? chosen : (int?)null;

        public void Begin()
        {
            next = 0;
            chosen = NOBODY;
        }

        public void MoveTo(int tick)
        {
            int ahead = path.FirstAhead(next, tick);
            if (ahead != next)
            {
                next = ahead;
                chosen = path[next - 1].Node;
            }
        }
    }
}
