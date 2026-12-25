using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Hands a use on to those it names.</summary>
    internal sealed class Relay : Thing
    {
        private readonly Effect effect;

        // Relays can name each other, and a use does not go round.
        private bool isHandingOn;

        public Relay(Entity entity, Surroundings around)
            : base(entity) => effect = new Effect(entity, around);

        public override void Use(Entity user)
        {
            if (isHandingOn)
            {
                return;
            }

            isHandingOn = true;
            try
            {
                effect.SetOff(user);
            }
            finally
            {
                isHandingOn = false;
            }
        }
    }
}
