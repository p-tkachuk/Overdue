using System.Numerics;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Scenes
{
    /// <summary>
    /// A thing that is stuck by one of its spots to a spot of somebody: by a script, or without one.
    /// </summary>
    internal sealed class HeldThing
    {
        // Where it would be if it were not stuck, while it is somewhere else.
        private Whereabouts own;
        private bool isAway;

        /// <summary>One that no script has.</summary>
        public HeldThing(Entity thing, string ownSpot, Entity holder, string spot)
        {
            Thing = thing;
            OwnSpot = ownSpot;
            Holder = holder;
            Spot = spot;
        }

        public HeldThing(Grip grip, string ownSpot, Entity holder, string spot, string name)
            : this(grip.Entity, ownSpot, holder, spot)
        {
            Grip = grip;
            Name = name;
        }

        public Entity Thing { get; }

        /// <summary>How the thing's actor has it; null when no script has stuck it.</summary>
        public Grip Grip { get; }

        public string OwnSpot { get; }

        public Entity Holder { get; }

        /// <summary>The spot of the holder.</summary>
        public string Spot { get; }

        /// <summary>By which the holder's script lets go of it; null when no script has stuck it.</summary>
        public string Name { get; }

        /// <summary>Whether it has had its turn since it was taken out.</summary>
        public bool IsPut { get; set; }

        /// <summary>Puts it back where it would be if it were not stuck.</summary>
        public void TakeOut(long tick)
        {
            IsPut = false;
            if (isAway)
            {
                own.GiveBack(Thing, tick);
                isAway = false;
            }
        }

        /// <summary>Puts it so that its spot lies on another one, and notes where it was.</summary>
        public void PutTo(in SpotOnModel spot, in Spot place, long tick)
        {
            own = Whereabouts.Of(Thing, tick);
            isAway = true;
            Vector3 angles = Facing.Of(spot.At(Drawn.StanceOf(Thing, Vector3.Zero, Vector3.Zero)))
                .AnglesTo(Facing.Of(place));

            // From where it stands to the spot it is as far there as here.
            Vector3 toSpot = spot.At(Drawn.StanceOf(Thing, Vector3.Zero, angles)).First;
            Thing.PutAt(place.First - toSpot, angles);
        }
    }
}
