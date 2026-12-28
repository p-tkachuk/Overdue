using System.Collections.Generic;

namespace Overdue.Stories
{
    /// <summary>
    /// All that lasts from level to level, from a new game or a loaded save on. Held by Play; written by the parts
    /// whose share it has, read by everybody.
    /// </summary>
    public sealed class Story
    {
        /// <summary>
        /// How long it has been played, in milliseconds of the game's time. Play moves it on with the clock.
        /// </summary>
        public long Played { get; set; }

        /// <summary>
        /// How much of that went by in the battle that goes on, or was the last, while its time did not stand still.
        /// Written by the running battle, which begins anew with 0. A save does not have it.
        /// </summary>
        public long PlayedInBattles { get; set; }

        /// <summary>The numbers and texts of the dialogs.</summary>
        public Variables Variables { get; } = new Variables();

        /// <summary>The files and windows of the dialogs that are open.</summary>
        public OpenDialogs Open { get; } = new OpenDialogs();

        /// <summary>Who is in the party and who has been, their figures and gear, money and things.</summary>
        public Party Party { get; } = new Party();

        public Quests Quests { get; } = new Quests();

        /// <summary>What experience is worth in the part of the story that is played.</summary>
        public LevelWorth Worth { get; } = new LevelWorth();

        /// <summary>The shops that dialogs have made and that nobody has left yet.</summary>
        public ShopStock Shops { get; } = new ShopStock();

        /// <summary>The bugs for its MysTech devices. What is inside a device is with the device's thing.</summary>
        public BugBox Bugs { get; } = new BugBox();

        /// <summary>
        /// The photographs that it has taken. A new story has none, and so has the story of a save as Saves reads it:
        /// Flow puts them in.
        /// </summary>
        public Photographs Photographs { get; } = new Photographs();

        /// <summary>What does not come back when its map is entered again.</summary>
        public Gone Gone { get; } = new Gone();

        /// <summary>The battles that have been fought and do not start again, in their order.</summary>
        public IList<FoughtBattle> Fought { get; } = new List<FoughtBattle>();

        /// <summary>
        /// The classes for whose meeting a dialog has named an entry, in the order in which they were named, the same
        /// two more than once if they were. Written by the part Orders, and by Saves for those of a save, which has
        /// room for nine, and for 39 letters of each text.
        /// </summary>
        public IList<ClassPair> Pairs { get; } = new List<ClassPair>();

        /// <summary>The blocks of a save that no part understands, written back as they were.</summary>
        public IList<byte[]> Unread { get; } = new List<byte[]>();
    }
}
