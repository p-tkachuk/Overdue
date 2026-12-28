using Overdue.Dialogs;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// The course of a battle while it goes on: whose turn it is and what becomes of it, for whom the player chooses,
    /// who has fallen, and when it is decided. Kept by the part Battles, one for the program; asked by the running
    /// battle, which begins and ends battles, brings people into them and lets them go, and is the
    /// <see cref="ICourse"/> for the others: what stands there under the same name it hands on to here.
    /// </summary>
    public interface ITurns
    {
        /// <summary>
        /// A battle begins, and all that is asked here until the next one is about it. Asked before anything of its
        /// opening is shown.
        /// </summary>
        /// <param name="course">
        /// Is told by <see cref="ICourse.End"/> when it is decided, and asked nothing else.
        /// </param>
        /// <param name="dialogs">Those of the story, whose entries are run.</param>
        void Begin(Story story, Battle battle, ICourse course, IDialogsRun dialogs);

        /// <summary>
        /// One tick. Asked in <see cref="Phase.Arriving"/> and <see cref="Phase.Fighting"/>, after
        /// <see cref="IStage.Tick"/>.
        /// </summary>
        void Tick();

        /// <summary>One frame, in which the battle's time goes by, unless it stands still.</summary>
        /// <param name="seconds">Of the clock, which a turn does not stop.</param>
        void Frame(float seconds);

        /// <summary>See <see cref="ICourse.CanChoose"/>.</summary>
        bool CanChoose(Fighter who);

        /// <summary>See <see cref="ICourse.ChooseFor"/>.</summary>
        void ChooseFor(Fighter who);

        /// <summary>See <see cref="ICourse.Choose"/>. <see cref="Deed.Use"/> does not end a choice.</summary>
        void Choose(Turn turn);

        /// <summary>See <see cref="ICourse.EndStep"/>.</summary>
        void EndStep();

        /// <summary>See <see cref="ICourse.EndTurn"/>.</summary>
        void EndTurn();

        /// <summary>
        /// What is being done in the turn that goes on counts as over, however far it is, and the turn goes on behind
        /// it. Asked when somebody has come into the battle whom a dialog has brought.
        /// </summary>
        void GoOn();

        /// <summary>See <see cref="ICourse.Exchange"/>.</summary>
        void Exchange(Spot one, Spot other);

        /// <summary>See <see cref="ICourse.Remove"/>. Not for one of the party.</summary>
        void Remove(Fighter who);

        /// <summary>
        /// The waiting turns of somebody and those aimed at him are off. Who has lost one that was aimed at him is
        /// ready again. Asked when one of the party leaves the battle.
        /// </summary>
        void Drop(Fighter who);

        /// <summary>The same for the waiting turns that go to a spot. Asked when somebody comes to it.</summary>
        void Drop(Spot spot);

        /// <summary>See <see cref="ICourse.Tell"/>. In every phase.</summary>
        void Tell(Block block, string key);
    }
}
