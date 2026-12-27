using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>What is heard in the screen of a shop, the same wherever the party is.</summary>
    internal sealed class ShopSounds
    {
        /// <summary>The screen comes from above, or goes there.</summary>
        public const string COMES_OR_GOES = "distant_event";

        /// <summary>The other side slides in.</summary>
        public const string OTHER_SIDE = "displaychange";

        /// <summary>The player comes to another control.</summary>
        public const string POINTED = "movesel3";

        /// <summary>Another line gets selected.</summary>
        public const string SELECTED = "done";

        /// <summary>More or less of a line is wanted.</summary>
        public const string CHOSEN = "backdoor";

        /// <summary>A trade is done, or all that was chosen is taken back.</summary>
        public const string TRADED = "processing";

        private const string BEFORE = "ui/gen/ui_gen_";
        private const string ENDING = ".wav";

        private readonly IMachine machine;

        public ShopSounds(IMachine machine) => this.machine = machine;

        /// <param name="name">One of the names above.</param>
        public void Play(string name) =>
            machine.Play(SoundCue.Everywhere(BEFORE + name + ENDING, kind: SoundKind.Interface));
    }
}
