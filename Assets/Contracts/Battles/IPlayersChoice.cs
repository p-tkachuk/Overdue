using System.Collections.Generic;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// How the player says what one of the party is to do: commands, lists and aims, with the pointer and with keys.
    /// What he has chosen it gives to <see cref="ICourse"/> as a <see cref="Turn"/>, and it decides nothing about what
    /// comes of it. It paints only what can be clicked. The rest is painted by <see cref="IBattleScreen"/>, which
    /// asks here what is being chosen. One for the program.
    /// </summary>
    public interface IPlayersChoice
    {
        /// <summary>
        /// Begins with a battle as soon as its opening has ended, before anybody has gone to his place, and again,
        /// with the same battle, when the party has changed. What was being chosen is cut off, and neither the course
        /// nor the view hears of it. Some of it is kept, also for the next battle; what was taken to aim with is not
        /// when <see cref="Settings.Choices.MendsLeftoverAim"/> is on.
        /// </summary>
        void Begin(Battle battle, ICourse course, Party party);

        /// <summary>A key goes down that no window of a dialog has taken.</summary>
        /// <returns>Whether it was meant for the battle; else it does what it is bound to.</returns>
        bool Press(string key);

        /// <summary>One frame, behind the keys and behind what the battle has done in it.</summary>
        /// <param name="isPointers">
        /// Whether the pointer is for the battle. A window of a dialog, a menu or a tool can have it.
        /// </param>
        void Frame(bool isPointers);

        /// <summary>Adds what can be clicked now: commands, icons, faces and a list.</summary>
        void Paint(List<Cutout> to);

        /// <summary>
        /// Those of the party who have a plaque, from the left to the right: the leader first, then the others in the
        /// order in which they joined. This and all below is as the last <see cref="Frame"/> has left it.
        /// </summary>
        IReadOnlyList<Fighter> Party { get; }

        /// <summary>
        /// The one over whose plaque there are commands, or what comes after them; null for nobody. One who is dead or
        /// has no will of his own is asked too, only without commands. The battle goes on while it is about commands;
        /// <see cref="Battle.Choosing"/> says when the player chooses. It may have begun for somebody else.
        /// </summary>
        Fighter Asked { get; }

        /// <summary>
        /// Whether the player is to say at whom: the icons of the enemies and the faces are up. After a choice that
        /// could not be done it can be so without <see cref="Asked"/>: they stay where they were, and none has a mark.
        /// </summary>
        bool IsAiming { get; }

        /// <summary>
        /// The enemies by the places of their icons, from the left. Null for one whose enemy is gone; his place stays
        /// until another one comes into the battle.
        /// </summary>
        IReadOnlyList<Fighter> Icons { get; }

        /// <summary>What is to be said of <see cref="Battle.AimedAt"/> and <see cref="Battle.AimedSpot"/>.</summary>
        Aimed Aimed { get; }

        /// <summary>The place in <see cref="Icons"/> at which it is aimed; below 0 for none.</summary>
        int AimedIcon { get; }

        /// <summary>The place in <see cref="Party"/> at which it is aimed; below 0 for none.</summary>
        int AimedFace { get; }

        /// <summary>
        /// Whether all on a side get a mark: every icon that has an enemy, or every face. It can stay so when it is
        /// aimed at nobody any more; whose side it is <see cref="Battle.AimedAt"/> tells then.
        /// </summary>
        bool IsWholeSide { get; }

        /// <summary>Whether what is aimed does good. Marks are green then, and red else.</summary>
        bool IsKind { get; }

        /// <summary>
        /// What the line of help says of what the player chooses; empty for nothing. The news of the battle wait
        /// behind it.
        /// </summary>
        string Help { get; }

        /// <summary>
        /// What the row of a list costs at which the player points, for the bars of <see cref="Asked"/>.
        /// </summary>
        ChoiceCost Cost { get; }

        /// <summary>
        /// For each of <see cref="Party"/> the bouge that his bar shows now. It runs after
        /// <see cref="Member.Bouge"/>, and what is dim goes by it.
        /// </summary>
        IReadOnlyList<float> ShownBouge { get; }
    }

    /// <summary>Whether something can be done to whom it is aimed at, and why not.</summary>
    public enum Aimed
    {
        /// <summary>It is aimed at nobody and at no spot.</summary>
        Nowhere,

        /// <summary>The player can have it done.</summary>
        Open,

        /// <summary>It cannot be done to him.</summary>
        Refused,

        /// <summary>A weapon that only strikes would have to be beside him.</summary>
        TooFar,

        /// <summary>Something stands between him and a weapon that shoots.</summary>
        NotClear,
    }

    /// <summary>What a choice would cost, for the bars of who is asked. All 0 for nothing.</summary>
    public readonly struct ChoiceCost
    {
        public ChoiceCost(int bouge, int nrg, int mostNrg)
        {
            Bouge = bouge;
            Nrg = nrg;
            MostNrg = mostNrg;
        }

        /// <summary>For a battle skill.</summary>
        public int Bouge { get; }

        /// <summary>For a power of a MysTech device.</summary>
        public int Nrg { get; }

        /// <summary>For the highest power in the list. 0 when <see cref="Nrg"/> is.</summary>
        public int MostNrg { get; }
    }
}
