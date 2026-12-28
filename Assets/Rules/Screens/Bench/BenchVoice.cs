using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// Tells the player what has come of what he did: by a notice in the line of help, and by a sound.
    /// </summary>
    internal sealed class BenchVoice
    {
        private const float NOTICE_SECONDS = 2f;

        private readonly BenchState state;
        private readonly IMachine machine;

        public BenchVoice(BenchState state, IMachine machine)
        {
            this.state = state;
            this.machine = machine;
        }

        public void Say(string notice) => state.Desk.Say(notice, NOTICE_SECONDS);

        /// <summary>The notice that is there is gone.</summary>
        public void TakeBack() => state.Desk.Say(string.Empty, 0f);

        /// <summary>A bug has its seat.</summary>
        public void Okay() => Play("ui/gen/ui_gen_okay.wav");

        /// <summary>Something was refused.</summary>
        public void Failure() => Play("ui/gen/ui_gen_failure.wav");

        /// <summary>Another device is there.</summary>
        public void Select() => Play("ui/gen/ui_gen_select_yes.wav");

        /// <summary>A bug has eaten, or a device was emptied.</summary>
        public void Eat() => Play("ui/gen/plant_eat.wav");

        private void Play(string sound) => machine.Play(SoundCue.Everywhere(sound, 1f, false, SoundKind.Interface));
    }
}
