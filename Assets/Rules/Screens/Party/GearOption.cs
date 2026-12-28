using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>What a row of the list for a slot stands for.</summary>
    internal readonly struct GearOption
    {
        private GearOption(GearDeed deed, Thing thing)
        {
            Deed = deed;
            Thing = thing;
        }

        public static GearOption TakeOff => new GearOption(GearDeed.TakeOff, null);

        public static GearOption Keep => new GearOption(GearDeed.Keep, null);

        public GearDeed Deed { get; }

        /// <summary>What is put on; null for the other deeds.</summary>
        public Thing Thing { get; }

        public static GearOption PutOn(Thing thing) => new GearOption(GearDeed.PutOn, thing);
    }

    internal enum GearDeed
    {
        /// <summary>Nothing is to be in the slot.</summary>
        TakeOff,

        /// <summary>All stays as it is.</summary>
        Keep,

        PutOn,
    }
}
