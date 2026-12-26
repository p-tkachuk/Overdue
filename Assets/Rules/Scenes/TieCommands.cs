using Overdue.Cutscenes;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>The commands of scripts for what ties two together: beams, and things in hands.</summary>
    internal sealed class TieCommands
    {
        // Where the arguments of a thing in a hand stand, behind the name.
        private const int OWN_SPOT = 1;
        private const int HOLDER = 2;
        private const int SPOT = 3;

        private readonly ICutscenes cutscenes;
        private readonly Casting casting;
        private readonly Beams beams;
        private readonly Hands hands;

        public TieCommands(ICutscenes cutscenes, Casting casting, Beams beams, Hands hands)
        {
            this.cutscenes = cutscenes;
            this.casting = casting;
            this.beams = beams;
            this.hands = hands;
        }

        public void AddTo(CommandBook book)
        {
            book.AddForSomebody("beam", Shine);
            book.AddForSomebody("stickto", Stick);
            book.AddForSomebody("unstick", (run, grip, command) => hands.LetGo(grip.Entity, command.Text(0)));
        }

        private void Shine(ScriptRun run, Grip grip, ICutsceneCommand command)
        {
            if (!run.IsSkipped && cutscenes.Beam(command.Arguments) is IBeam beam && beam.TargetActor is int target)
            {
                beams.Add(beam, grip.Entity, casting.GripOf(run.Cast, target)?.Entity);
            }
        }

        private void Stick(ScriptRun run, Grip grip, ICutsceneCommand command)
        {
            Entity holder = casting.GripOf(run.Cast, command.Whole(HOLDER) - 1)?.Entity;
            if (holder != null && holder != grip.Entity)
            {
                hands.Stick(grip, command.Text(OWN_SPOT), holder, command.Text(SPOT), command.Text(0));
            }
        }
    }
}
