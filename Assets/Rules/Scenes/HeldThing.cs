using System.Numerics;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Scenes
{
    /// <summary>A thing that is stuck by one of its spots to a spot of somebody.</summary>
    internal sealed class HeldThing
    {
        // Where its script has it, while it is somewhere else.
        private Whereabouts own;
        private bool isAway;

        public HeldThing(Grip grip, string ownSpot, Entity holder, string spot, string name)
        {
            Grip = grip;
            OwnSpot = ownSpot;
            Holder = holder;
            Spot = spot;
            Name = name;
        }

        /// <summary>How the thing's actor has it.</summary>
        public Grip Grip { get; }

        public Entity Thing => Grip.Entity;

        public string OwnSpot { get; }

        public Entity Holder { get; }

        /// <summary>The spot of the holder.</summary>
        public string Spot { get; }

        public string Name { get; }

        /// <summary>Whether it has had its turn since it was taken out.</summary>
        public bool IsPut { get; set; }

        /// <summary>Puts it back where its script has it.</summary>
        public void TakeOut(long tick)
        {
            IsPut = false;
            if (isAway)
            {
                own.GiveBack(Thing, tick);
                isAway = false;
            }
        }

        /// <summary>Puts it so that its spot lies on another one, and notes where its script has it.</summary>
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
