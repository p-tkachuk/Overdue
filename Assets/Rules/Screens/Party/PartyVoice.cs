using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// Tells the player what has come of what he did: by a sound, and by a notice in place of the help.
    /// </summary>
    internal sealed class PartyVoice
    {
        /// <summary>He has set the shields.</summary>
        public const string OKAY = "ui/gen/ui_gen_okay.wav";

        /// <summary>He has clicked on something.</summary>
        public const string SELECT = "ui/gen/ui_gen_select_yes.wav";

        /// <summary>Another row is chosen.</summary>
        public const string MOVE = "ui/gen/ui_gen_movesel3.wav";

        /// <summary>He has used something or decided what to wear.</summary>
        public const string GOOD = "ui/gen/ui_gen_chng_good.wav";

        /// <summary>He has given up.</summary>
        public const string ERROR = "ui/gen/ui_gen_error.wav";

        private const float NOTICE_SECONDS = 2f;

        private readonly PartyState state;
        private readonly IMachine machine;

        public PartyVoice(PartyState state, IMachine machine)
        {
            this.state = state;
            this.machine = machine;
        }

        public void Play(string sound) => machine.Play(SoundCue.Everywhere(sound, 1f, false, SoundKind.Interface));

        public void Say(string notice) => state.Desk.Say(notice, NOTICE_SECONDS);

        /// <summary>Takes the notice back that is there, if any.</summary>
        public void TakeBack() => state.Desk.Say(string.Empty, 0f);
    }
}
