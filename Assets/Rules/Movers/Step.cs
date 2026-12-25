using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>What a body wants to do in this tick.</summary>
    internal readonly struct Step
    {
        public Step(Entity body, Pose to, bool isLast = false)
        {
            Body = body;
            From = Pose.Of(body);
            To = to;
            IsLast = isLast;
        }

        public Entity Body { get; }

        public Pose From { get; }

        public Pose To { get; }

        /// <summary>Whether it comes to the end of its way with that.</summary>
        public bool IsLast { get; }

        public bool IsNowhere => From.Place == To.Place && From.Angles == To.Angles;
    }
}
