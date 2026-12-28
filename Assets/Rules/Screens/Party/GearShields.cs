using Overdue.Painting;
using Overdue.Parties;

namespace Overdue.Screens
{
    /// <summary>
    /// Sets the shields of a member as the player drags their row or presses keys there. It is heard once from the time
    /// that he takes hold of it until he lets go, and also when he only clicked on it.
    /// </summary>
    internal sealed class GearShields
    {
        private readonly PartyState state;
        private readonly PartyVoice voice;
        private readonly IThings things;
        private readonly NumberSlider slider;
        private bool wasHeard;
        private bool isClicked;

        public GearShields(PartyState state, PartyControls controls, PartyVoice voice, IThings things)
        {
            this.state = state;
            this.voice = voice;
            this.things = things;
            slider = controls.Shields;
            slider.Changed = Change;
            slider.Settled = Settle;
        }

        /// <summary>The page is shown, and the player has hold of nothing.</summary>
        public void Begin() => wasHeard = isClicked = false;

        /// <summary>The player has clicked somewhere. Only his last click counts.</summary>
        /// <param name="isOnRow">Whether it was on the row, also when that has changed nothing.</param>
        public void Click(bool isOnRow) => isClicked = isOnRow;

        private void Change()
        {
            things.SetShields(state.Member, (int)slider.Bar.Value);
            BeHeard();
        }

        private void Settle()
        {
            if (isClicked)
            {
                BeHeard();
            }

            Begin();
        }

        private void BeHeard()
        {
            if (!wasHeard)
            {
                wasHeard = true;
                voice.Play(PartyVoice.OKAY);
            }
        }
    }
}
