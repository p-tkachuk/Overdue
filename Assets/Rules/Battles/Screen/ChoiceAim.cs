using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>
    /// Who or what is aimed at, as it was judged when the aim was made. An aim at an enemy is one at the place of his
    /// icon.
    /// </summary>
    internal sealed class ChoiceAim
    {
        private const int NONE = -1;

        private readonly ChoiceState state;
        private readonly ChoiceIcons icons;

        // Of the icon or the face.
        private Aimed judged;

        // Without a fight nothing is marked, but a whole side is again in the next one.
        private bool isAtRest;

        public ChoiceAim(ChoiceState state, ChoiceIcons icons)
        {
            this.state = state;
            this.icons = icons;
        }

        public Aimed Aimed => IsAtSomebody ? judged : Spot != null ? Aimed.Open : Aimed.Nowhere;

        /// <summary>Below 0 for none.</summary>
        public int Icon { get; private set; } = NONE;

        /// <summary>Below 0 for none.</summary>
        public int Face { get; private set; } = NONE;

        /// <summary>
        /// Null for none. It can be there beside an icon or a face, when something else is still taken as the player
        /// chooses a step.
        /// </summary>
        public Spot Spot { get; set; }

        /// <summary>
        /// The side of which all are meant; null for none. It stays when nobody is aimed at any more, also for the next
        /// battle, unless that is mended.
        /// </summary>
        public Side? WholeSide { get; set; }

        /// <summary>Whether it can be seen now that a whole side is meant.</summary>
        public bool IsWholeSide => WholeSide != null && !isAtRest;

        public bool IsOpenAtSomebody => IsAtSomebody && judged == Aimed.Open;

        /// <summary>
        /// Whether it does good. It stays when nothing is aimed at any more, also for the next battle, unless that is
        /// mended.
        /// </summary>
        public bool IsKind { get; set; }

        private bool IsAtSomebody => Icon >= 0 || Face >= 0;

        public void AtIcon(int place, Aimed aimed)
        {
            Icon = place;
            Face = NONE;
            judged = aimed;
        }

        public void AtFace(int place, Aimed aimed)
        {
            Icon = NONE;
            Face = place;
            judged = aimed;
        }

        /// <summary>It is aimed at nobody any more. An aimed spot stays.</summary>
        public void DropWhom()
        {
            Icon = NONE;
            Face = NONE;
        }

        /// <summary>It is aimed at nobody and at no spot any more.</summary>
        public void Drop()
        {
            DropWhom();
            Spot = null;
        }

        /// <summary>The player aims anew: nobody is aimed at yet, and no whole side is meant.</summary>
        public void Renew()
        {
            DropWhom();
            WholeSide = null;
        }

        /// <summary>One frame without a fight.</summary>
        public void Rest() => isAtRest = true;

        /// <summary>
        /// One frame of a fight. What could have been done to somebody cannot be when he has died, when nobody has his
        /// icon, or when icons and faces are not up. An aim that was refused stays, and is at whoever gets the icon.
        /// </summary>
        /// <param name="areTargetsUp">Whether icons and faces are.</param>
        public void Follow(bool areTargetsUp)
        {
            isAtRest = false;
            if (IsOpenAtSomebody && (!areTargetsUp || (Icon >= 0 && icons.At(Icon)?.IsDead != false)))
            {
                DropWhom();
            }
        }

        /// <summary>Writes it into the battle, so that it can be seen in the level.</summary>
        public void Tell(Battle battle)
        {
            battle.AimedSpot = Spot;
            battle.AimedAt.Clear();
            foreach (Fighter one in Meant())
            {
                battle.AimedAt.Add(one);
            }
        }

        private IEnumerable<Fighter> Meant()
        {
            if (IsWholeSide)
            {
                return (WholeSide == Side.Enemy ? icons.Places : state.Party).Where(one => one?.IsDead == false);
            }

            Fighter target = Icon >= 0 ? icons.At(Icon) : Face >= 0 ? state.InParty(Face) : null;
            return target == null ? Array.Empty<Fighter>() : new[] { target };
        }
    }
}
