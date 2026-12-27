using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>
    /// Chooses for those whom the player does not command, and for one of the party who has lost his mind. It changes
    /// nothing. Kept by the part Battles, one for the program; asked by the running battle and by the deeds.
    /// </summary>
    public interface ITactician
    {
        /// <summary>
        /// What somebody does in this turn, one after the other: the rules are looked through, and where only one of
        /// several moves is to be made, chance picks it.
        /// </summary>
        /// <param name="tactics">Those that his record names.</param>
        /// <returns>Empty when no rule holds.</returns>
        IReadOnlyList<Move> Choose(Battle battle, Fighter who, Tactics tactics);

        /// <summary>
        /// Where a move is aimed now: the spot of whom it is aimed at, or one that it names itself and on which nobody
        /// has to be. Asked anew for each move, as things have changed since the one before, and chance can play a part.
        /// </summary>
        /// <returns>Null when there is nobody and nothing like that. Who is there can be dead.</returns>
        Spot Find(Battle battle, Fighter who, Aim aim);

        /// <summary>To which spot somebody goes who hides, for <see cref="MoveKind.Hide"/>.</summary>
        /// <returns>Null when nobody sees him, or when there is no such spot to which he can get.</returns>
        Spot FindCover(Battle battle, Fighter who);
    }
}
