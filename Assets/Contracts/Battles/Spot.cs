using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Battles
{
    /// <summary>
    /// A place of a running battle on which one can stand. Who stands there is in <see cref="Fighter.Spot"/>. Made by
    /// <see cref="IField.Lay"/>.
    /// </summary>
    public sealed class Spot
    {
        /// <param name="entity">Made for this spot and in the level already.</param>
        public Spot(Block block, Entity entity)
        {
            Block = block;
            Entity = entity;
            Ways = block.Ways.ToList();
        }

        /// <summary>What the layout says of it.</summary>
        public Block Block { get; }

        /// <summary>
        /// What stands for it in the level: nobody sees it or runs into it, but scripts can be played towards it, and
        /// dialogs know its number. It says where the spot is, so whoever moves the spot moves this.
        /// </summary>
        public Entity Entity { get; }

        public Vector3 Place => Entity.Place;

        /// <summary>
        /// Where one can step from here, at first as the layout says. Written by the commands of the battle, which can
        /// add a way or take one away. A way to a number that no spot has leads nowhere.
        /// </summary>
        public IList<Way> Ways { get; }

        /// <summary>
        /// Whether a way leads from here to a spot, which then is beside this one. This one need not be beside it.
        /// </summary>
        public bool LeadsTo(Spot spot) => Ways.Any(way => way.To == spot.Block.Number);
    }
}
