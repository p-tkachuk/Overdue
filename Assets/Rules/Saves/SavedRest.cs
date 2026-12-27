using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Until when a nest or a flower rests that was harvested. For a save, to wake up is what it does by itself next.
    /// </summary>
    internal static class SavedRest
    {
        /// <summary>The tick in which it wakes up, which can be over already; 0 for one that does not rest.</summary>
        public static long Of(in SavedEntity saved)
        {
            int deed = saved.Numbers.Whole(EntityPlaces.NEXT_DEED);
            return deed == Deeds.NEST_WAKES_UP || deed == Deeds.FLOWER_WAKES_UP ? saved.Next : 0;
        }

        public static void Write(EntityChange change)
        {
            Entity now = change.Now;
            if (now.RestsUntil != change.Was.RestsUntil)
            {
                bool isFlower = now.Kind?.Nature == Nature.Pickup;
                change.Plan(now.RestsUntil, isFlower ? Deeds.FLOWER_WAKES_UP : Deeds.NEST_WAKES_UP);
            }
        }
    }
}
