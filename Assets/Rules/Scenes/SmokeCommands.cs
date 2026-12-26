using Overdue.Cutscenes;
using Overdue.Levels;
using Overdue.Particles;

namespace Overdue.Scenes
{
    /// <summary>The commands of scripts for smoke, sparks and the like.</summary>
    internal sealed class SmokeCommands
    {
        // Where the arguments of a plume stand, behind its number.
        private const int SPOT = 2;
        private const int FILE = 4;

        private const string NOWHERE = "null";
        private const string NOWHERE_TOO = "0";
        private const string END = "end";

        // For a plume that no script ends by its number. All that scripts have are below 1,000.
        private const int NUMBER_OF_NONE = 10000;

        private readonly IParticles particles;

        public SmokeCommands(IParticles particles)
        {
            this.particles = particles;
        }

        public void AddTo(CommandBook book)
        {
            book.AddForSomebody("np", (run, grip, command) =>
                Start(run, grip.Entity, new Plume(command.Text(FILE), SpotIn(command), command.Whole(0))));
            book.AddForSomebody("npsimple", (run, grip, command) =>
                Start(run, grip.Entity, new Plume(command.Text(0), null, NUMBER_OF_NONE)));
            book.AddForSomebody("npkill", (run, grip, command) => particles.Stop(grip.Entity, command.Whole(0)));
            book.AddForSomebody("npff", (run, grip, command) =>
                particles.Hurry(grip.Entity, command.Whole(0), command.SecondsAt(1)));
            book.AddForSomebody("particles", (run, grip, command) => Spray(grip.Entity, command));
        }

        // Null for no spot.
        private static string SpotIn(ICutsceneCommand command)
        {
            string spot = command.Text(SPOT);
            return spot.Length == 0 || spot == NOWHERE_TOO || Finder.IsSame(spot, NOWHERE) ? null : spot;
        }

        private void Start(ScriptRun run, Entity whose, Plume plume)
        {
            if (!run.IsSkipped)
            {
                particles.Start(whose, plume);
            }
        }

        private void Spray(Entity whose, ICutsceneCommand command)
        {
            if (Finder.IsSame(command.Text(1), END))
            {
                particles.EndSpray(whose, command.Text(0));
            }
            else
            {
                particles.Spray(whose, command.Text(0), command.Text(1));
            }
        }
    }
}
