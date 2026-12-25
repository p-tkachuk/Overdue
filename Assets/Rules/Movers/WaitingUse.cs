using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>What was set off and comes only after a delay.</summary>
    internal sealed class WaitingUse : Thing
    {
        /// <summary>The class of its entity, which is in no map but in saves.</summary>
        public const string CLASS = "waiting_use";

        private readonly Surroundings around;

        public WaitingUse(Entity entity, Surroundings around)
            : base(entity) => this.around = around;

        public override void Enter()
        {
            Entity.Mover ??= new Motion();
            Entity.Take(Driver.Mover);
            around.Later.Begin();
        }

        public override void Tick()
        {
            if (around.Now < Entity.Mover.Due || around.Names.AreBusy)
            {
                return;
            }

            // It leaves first, as anything can come of the rest.
            around.Later.End(this);

            // That it is on says that the leader has set it off.
            string message = Wording.TextOf(Entity, Effect.MESSAGE);
            if (Entity.Mover.IsOn && message.Length > 0)
            {
                around.Requests.Say(message);
            }

            around.Names.Use(Wording.TextOf(Entity, Effect.TARGET), Entity);
        }
    }
}
