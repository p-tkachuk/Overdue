using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>A zone that sets something off when somebody is in it, or when it is used.</summary>
    internal abstract class Zone : Thing
    {
        private const string ENTRY = "sequence";
        private const string LINE = "touchconsole";

        private readonly Effect effect;
        private readonly string entry;
        private readonly string line;

        protected Zone(Entity entity, Surroundings around)
            : base(entity)
        {
            Around = around;
            effect = new Effect(entity, around);
            entry = Wording.TextOf(entity, ENTRY);
            line = Wording.TextOf(entity, LINE);
        }

        protected Surroundings Around { get; }

        /// <summary>
        /// Does all that it is there for. Anything can come of that, even a use of this zone, so it has to be written
        /// before that it went off.
        /// </summary>
        /// <param name="by">Null for nobody.</param>
        protected void GoOff(Entity by)
        {
            effect.SetOff(by);
            if (entry.Length > 0)
            {
                Around.Requests.RunEntry(entry);
            }

            if (line.Length > 0)
            {
                Around.Requests.RunLine(line);
            }
        }
    }
}
