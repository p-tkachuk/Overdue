using System;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>
    /// The course of the battle that goes on. Kept by the running battle, which hands it to the deeds, the screen and
    /// the commands; they decide nothing themselves. After the end nothing happens any more.
    /// </summary>
    public interface ICourse
    {
        /// <summary>
        /// Whether the player can choose for one of the party: he lives, and his gauge is full. Nothing else counts. So
        /// it is yes for one without a will of his own too, while the player chooses, and while a turn goes on.
        /// </summary>
        bool CanChoose(Fighter who);

        /// <summary>The player begins to choose for one of the party, which stops the battle's time.</summary>
        /// <param name="who">
        /// Null when he gives it up or it could not be done; it can be that nobody is chosen for by then. Nothing is
        /// said of it here: <see cref="IPlayersChoice"/> adds the news.
        /// </param>
        void ChooseFor(Fighter who);

        /// <summary>
        /// The player has chosen: the turn waits for its time, and nobody is chosen for any more. It can come without
        /// <see cref="ChooseFor"/>, for another one than that, and for one who is dead.
        /// </summary>
        void Choose(Turn turn);

        /// <summary>What comes before the battle has been shown, and everybody goes to his spot.</summary>
        void EndOpening();

        /// <summary>The script of a step has come to its end.</summary>
        void EndStep();

        /// <summary>The turn that goes on is over, whatever is still shown of it.</summary>
        void EndTurn();

        /// <summary>
        /// The battle ends. <see cref="Outcome.Ended"/> is for a dialog that ends it: it is over at once, the entry for a
        /// victory runs, but there is nothing to be shown of one, and what the beaten have left is not found.
        /// </summary>
        void End(Outcome outcome);

        /// <summary>
        /// The battle ends at once, and the party gets the money and the experience that it would get for beating those
        /// who still live, but none of the things. It is no victory: neither the scene and the pages of one are shown,
        /// nor does its entry run.
        /// </summary>
        void GiveVictory();

        /// <summary>Somebody comes into the battle.</summary>
        /// <param name="spot">The name or the number of the spot, as a dialog writes it.</param>
        /// <param name="script">A script that brings him there; null for none.</param>
        /// <param name="then">Is run once, when he is there, or at once when he does not come.</param>
        /// <returns>Null when there is no such spot, when it is taken, or when the data has no such record.</returns>
        Fighter Bring(GameRecord record, string spot, string script, Action then);

        /// <summary>
        /// Those on two spots change places at once. Where only one is taken, he goes to the other.
        /// </summary>
        void Exchange(Spot one, Spot other);

        /// <summary>Somebody leaves the battle as if he had died.</summary>
        void Remove(Fighter who);

        /// <summary>One of the party leaves the battle and the party, and another comes in his place.</summary>
        /// <param name="who">His name, as a dialog writes it, in any case.</param>
        /// <param name="with">The same for the other one; null for nobody.</param>
        void Swap(string who, string with);

        /// <summary>
        /// Runs the entry of the dialogs that a block of the layout has for something that happens; nothing without
        /// one.
        /// </summary>
        void Tell(Block block, string key);
    }
}
