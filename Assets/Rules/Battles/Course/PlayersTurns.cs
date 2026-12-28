namespace Overdue.Battles
{
    /// <summary>What the player chooses for the party. The time stands still while he does.</summary>
    internal sealed class PlayersTurns
    {
        private readonly CourseState state;
        private readonly WaitingTurns waiting;
        private readonly IBattleSpells spells;

        // Kept from one battle to the next: a choice that the end has cut off is still to be closed there, though it is
        // for nobody.
        private bool isOpen;

        public PlayersTurns(CourseState state, WaitingTurns waiting, IBattleSpells spells)
        {
            this.state = state;
            this.waiting = waiting;
            this.spells = spells;
        }

        /// <summary>The player begins to choose for somebody, also when he already does for another one.</summary>
        public void ChooseFor(Fighter who)
        {
            state.Battle.Choosing = who;
            state.StopTime();
            spells.Hide(who);
            isOpen = true;
        }

        /// <summary>He gives it up.</summary>
        public void GiveUp()
        {
            if (Close() && state.Battle.Choosing != null)
            {
                spells.Reveal(state.Battle.Choosing);
            }

            state.Battle.Choosing = null;
        }

        /// <summary>He has chosen. To use what is at a spot does not close the choice.</summary>
        public void Choose(Turn turn)
        {
            waiting.Add(turn);
            if (turn.Deed != Deed.Use)
            {
                Close();
                state.Battle.Choosing = null;
            }
        }

        /// <summary>The choice that is open is over, and the time does not stand still for it any more.</summary>
        /// <returns>Whether one was open.</returns>
        private bool Close()
        {
            if (!isOpen)
            {
                return false;
            }

            isOpen = false;
            state.LetTimeGoOn();
            return true;
        }
    }
}
