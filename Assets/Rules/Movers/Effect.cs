using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>
    /// What a thing sets off when it goes off: its message for the leader, and all that have the name in its target.
    /// </summary>
    internal sealed class Effect
    {
        /// <summary>The key of the line that the leader is shown.</summary>
        public const string MESSAGE = "message";

        /// <summary>The key of the name of those that are used.</summary>
        public const string TARGET = "target";

        private const string DELAY = "delay";

        private readonly Entity source;
        private readonly Surroundings around;
        private readonly string message;
        private readonly string target;
        private readonly double delay;

        public Effect(Entity source, Surroundings around)
        {
            this.source = source;
            this.around = around;
            message = Wording.TextOf(source, MESSAGE);
            target = Wording.TextOf(source, TARGET);
            delay = Wording.NumberOf(source, DELAY);
        }

        /// <summary>Does it now, or has it done later.</summary>
        /// <param name="by">Who or what sets the thing off; null for nobody.</param>
        public void SetOff(Entity by)
        {
            bool isShown = message.Length > 0 && around.IsLeader(by);
            if (delay > 0)
            {
                if (isShown || target.Length > 0)
                {
                    around.Later.Add(target, message, isShown, Pace.Ticks(delay));
                }

                return;
            }

            if (isShown)
            {
                around.Requests.Say(message);
            }

            around.Names.Use(target, source);
        }
    }
}
