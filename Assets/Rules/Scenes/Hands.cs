using System;
using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>
    /// The things that are stuck to a spot of somebody. They are there only to be seen: before scripts move anybody,
    /// each thing is back where its script has it, and in each frame it is put to the spot again.
    /// </summary>
    internal sealed class Hands
    {
        private readonly List<HeldThing> all = new List<HeldThing>();
        private readonly Level level;
        private readonly Clock clock;
        private readonly Spots spots;

        public Hands(Level level, Clock clock, Spots spots)
        {
            this.level = level;
            this.clock = clock;
            this.spots = spots;
        }

        /// <summary>Sticks a thing to somebody. It is let go of where it was stuck before.</summary>
        /// <param name="grip">How the thing's actor has it.</param>
        /// <param name="name">By which the holder can let go of it.</param>
        public void Stick(Grip grip, string ownSpot, Entity holder, string spot, string name)
        {
            LetGo(one => one.Thing == grip.Entity);
            all.Add(new HeldThing(grip, ownSpot, holder, spot, name));
            grip.Entity.Look.SeenWith = holder;
        }

        /// <summary>A holder lets go of what he has by this name.</summary>
        public void LetGo(Entity holder, string name) => LetGo(one => one.Holder == holder && one.Name == name);

        /// <summary>The actor who has a thing lets go of it, and so it is in nobody's hand any more.</summary>
        public void LetGo(Grip grip) => LetGo(one => one.Grip == grip);

        /// <summary>Everything is where its script has it.</summary>
        public void TakeOut()
        {
            foreach (HeldThing held in all)
            {
                held.TakeOut(level.Ticks);
            }
        }

        /// <summary>Puts everything into the hands as they are seen now.</summary>
        public void Show()
        {
            TakeOut();
            for (int at = all.Count - 1; at >= 0; at--)
            {
                if (!level.Has(all[at].Thing) || !level.Has(all[at].Holder))
                {
                    all[at].Thing.Look.SeenWith = null;
                    all.RemoveAt(at);
                }
            }

            foreach (HeldThing held in all)
            {
                Put(held);
            }
        }

        private void LetGo(Predicate<HeldThing> isMeant)
        {
            // Whoever is moved after this is moved where he belongs.
            TakeOut();
            foreach (HeldThing held in all)
            {
                if (isMeant(held))
                {
                    held.Thing.Look.SeenWith = null;
                }
            }

            all.RemoveAll(isMeant);
        }

        // What a thing is stuck to is put into its own place before it. Two that hold each other come to an end too.
        private void Put(HeldThing held)
        {
            if (held.IsPut)
            {
                return;
            }

            held.IsPut = true;
            foreach (HeldThing other in all)
            {
                if (other.Thing == held.Holder)
                {
                    Put(other);
                }
            }

            if (!held.Holder.Look.IsHidden
                && spots.TryFind(held.Thing, held.OwnSpot, out SpotOnModel own)
                && spots.TryFind(held.Holder, held.Spot, out SpotOnModel hand))
            {
                held.PutTo(own, hand.At(Drawn.StanceOf(held.Holder, clock.Share)), level.Ticks);
            }
        }
    }
}
