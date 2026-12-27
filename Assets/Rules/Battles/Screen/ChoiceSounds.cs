using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>What is heard as the player chooses.</summary>
    internal sealed class ChoiceSounds
    {
        private readonly IMachine machine;

        public ChoiceSounds(IMachine machine) => this.machine = machine;

        /// <summary>Something was chosen.</summary>
        public void Select() => Play("ui/gen/ui_gen_select.wav");

        /// <summary>It cannot be done.</summary>
        public void Fail() => Play("ui/gen/ui_gen_error.wav");

        private void Play(string name) => machine.Play(SoundCue.Everywhere(name, 1f, false, SoundKind.Interface));
    }
}
