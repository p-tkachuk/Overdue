using System.Collections.Generic;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>
    /// Where everybody stands to everybody else. It changes nothing but in <see cref="Lay"/>. Asked by all other
    /// pieces of the part Battles.
    /// </summary>
    public interface IField
    {
        /// <summary>
        /// Makes the spots of a layout, each with its entity in the level, down on the ground beneath it. Asked once,
        /// as a battle begins, while those who will fight still stand where the map or a dialog had them.
        /// </summary>
        void Lay(Battle battle);

        /// <summary>
        /// Whether one of the party can strike from a spot to another, and does not have to shoot: a way leads there,
        /// and they belong to the same area.
        /// </summary>
        bool CanStrike(Spot from, Spot to);

        /// <summary>
        /// The spots over which somebody goes to another, from the next one to the last, by as few ways as possible. It
        /// leads around spots that somebody has or is about to step to; the last one may be taken.
        /// </summary>
        /// <returns>Null when there is none; empty from a spot to itself.</returns>
        IReadOnlyList<Spot> PathTo(Battle battle, Spot from, Spot to);

        /// <summary>
        /// Whether nothing stands between a spot and who is on another, or that spot itself where nobody is: no wall,
        /// no window and nobody else into whom one can run. The dead are in nobody's way. False for a spot and itself.
        /// </summary>
        /// <param name="through">One more who is not in the way, never who is on the other spot; null for none.</param>
        bool IsClear(Battle battle, Spot from, Spot to, Fighter through = null);

        /// <summary>
        /// Whether somebody whom the player does not command can shoot there: it is clear and near enough.
        /// </summary>
        bool CanShoot(Battle battle, Spot from, Spot to);

        /// <summary>How far the effects of a blow, a skill or a spell reach.</summary>
        Reach ReachOf(IReadOnlyList<Effect> effects);

        /// <summary>
        /// Who is reached, alive and in the level, in the order of <see cref="Battle.Fighters"/>, also the one who does
        /// it and the one it is aimed at. Some spots shelter who stands there.
        /// </summary>
        /// <param name="around">Around which spot, for a reach that has a middle; null for others.</param>
        /// <param name="isTurned">Whether friends are meant by what is written for enemies, as with a kind
        /// spell.</param>
        IReadOnlyList<Fighter> ReachedBy(Battle battle, Reach reach, Spot around, bool isTurned = false);
    }

    /// <summary>Whom something reaches beside the one it is aimed at.</summary>
    public readonly struct Reach
    {
        public Reach(ReachKind kind, float distance, bool sparesParty, bool sparesEnemies)
        {
            Kind = kind;
            Distance = distance;
            SparesParty = sparesParty;
            SparesEnemies = sparesEnemies;
        }

        public ReachKind Kind { get; }

        /// <summary>From the middle; means nothing where <see cref="Kind"/> has none.</summary>
        public float Distance { get; }

        /// <summary>This and the next mean nothing for <see cref="ReachKind.One"/>.</summary>
        public bool SparesParty { get; }

        public bool SparesEnemies { get; }
    }

    public enum ReachKind
    {
        /// <summary>Nobody else.</summary>
        One,

        /// <summary>Those around the one it is aimed at.</summary>
        AroundTarget,

        /// <summary>Those around the one who does it.</summary>
        AroundSelf,

        /// <summary>All who are on the side of the party.</summary>
        Party,
    }
}
