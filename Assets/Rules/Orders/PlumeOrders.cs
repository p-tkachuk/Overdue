using Overdue.Asking;
using Overdue.Levels;
using Overdue.Particles;

namespace Overdue.Orders
{
    /// <summary>The commands for smoke and sparks. The part Particles does all of it.</summary>
    internal sealed class PlumeOrders
    {
        // The number of all that are asked for without one.
        private const int UNNUMBERED = 65536;

        private readonly IParticles particles;

        public PlumeOrders(IParticles particles) => this.particles = particles;

        public void AddTo(AimBook book)
        {
            book.AddForSomebody("np", 6, Start);
            book.AddForSomebody("npsimple", 2, (level, who, call) =>
                particles.Start(who, new Plume(call.Text(1), null, UNNUMBERED)));

            // A number that is not there is 0, which stops them all.
            book.AddForSomebody("npkill", 1, (level, who, call) =>
                particles.Stop(who, WholeNumber.Of(call.Number(1))));

            book.AddForSomebody("particle_starteffect", 3, (level, who, call) =>
                particles.Spray(who, call.Text(1), call.Text(2)));
            book.AddForSomebody("particle_stopeffect", 2, (level, who, call) =>
                particles.EndSpray(who, call.Text(1)));
            book.AddForSomebody("particle_stopalleffects", 1, (level, who, call) => particles.EndSpray(who));
        }

        // The third word and the fifth one mean nothing.
        private void Start(AimedLevel level, Entity who, ICall call)
        {
            string spot = call.Text(3);
            particles.Start(who, new Plume(
                call.Text(5), spot.Length > 0 ? spot : null, WholeNumber.Of(call.Number(1))));
        }
    }
}
