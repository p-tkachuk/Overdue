using Overdue.Files;

namespace Overdue.Battles
{
    /// <summary>
    /// What the course of the battle and the view hear of a choice: that it has begun, and how it ends. When something
    /// cuts it off, neither of them is told that the player has given it up; he can still do so later, also in the next
    /// battle.
    /// </summary>
    internal sealed class ChoiceRun
    {
        private readonly ChoiceState state;
        private readonly IBattleView view;
        private readonly IGameTexts texts;

        // Whether the view was turned for it, and is to be let go when it ends or is cut off.
        private bool isHeld;

        public ChoiceRun(ChoiceState state, IBattleView view, IGameTexts texts)
        {
            this.state = state;
            this.view = view;
            this.texts = texts;
        }

        /// <summary>
        /// Until a turn but <see cref="Deed.Use"/> is chosen, it cannot be done, or it is given up. Kept over the end
        /// of a battle.
        /// </summary>
        public bool HasBegun { get; private set; }

        /// <summary>Whether it has begun, and the battle still stands still for it.</summary>
        public bool GoesOn => HasBegun && state.Battle.Choosing != null;

        /// <summary>Whether something else than the player has ended it, and the view is still held.</summary>
        public bool WasEnded => isHeld && state.Battle.Choosing == null;

        /// <summary>The player begins to choose for somebody.</summary>
        public void Start(Fighter user)
        {
            state.Course.ChooseFor(user);
            HasBegun = true;
            isHeld = true;
            if (user.Spot != null)
            {
                view.LookFrom(user.Spot);
            }
        }

        /// <summary>
        /// He has chosen. For <see cref="Deed.Use"/> no choice has to begin, so it does not end one that was cut off
        /// before.
        /// </summary>
        public void Choose(Turn turn)
        {
            state.Course.Choose(turn);
            if (turn.Deed != Deed.Use)
            {
                HasBegun = false;
                LetGo();
            }
        }

        /// <summary>
        /// What he has chosen cannot be done. Nothing happens when that was so before and he tries again.
        /// </summary>
        public void Fail()
        {
            if (HasBegun)
            {
                state.Course.ChooseFor(null);
                HasBegun = false;
                LetGo();
            }
        }

        /// <summary>He does not go on with it, and the line of help says so.</summary>
        public void GiveUp()
        {
            state.Course.ChooseFor(null);
            HasBegun = false;
            isHeld = false;
            view.LetGo();
            state.Battle.News.Enqueue(texts.Text("SelectionAborted"));
        }

        /// <summary>The view is not held for it any more.</summary>
        public void LetGo()
        {
            if (isHeld)
            {
                isHeld = false;
                view.LetGo();
            }
        }

        /// <summary>A battle begins: whatever the view does, it is not for a choice of this one.</summary>
        public void Begin() => isHeld = false;
    }
}
