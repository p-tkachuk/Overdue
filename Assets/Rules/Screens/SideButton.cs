using System;
using Overdue.Painting;

namespace Overdue.Screens
{
    /// <summary>
    /// A control of a side: its place there, when it can be used, and what the line of help says of it.
    /// </summary>
    internal sealed class SideButton
    {
        private readonly int left;
        private readonly int top;
        private readonly Func<bool> isUseful;
        private readonly Func<string> help;

        /// <param name="button">At its place on the side, counted from the upper left corner of that.</param>
        /// <param name="isUseful">Whether a click would do something; null for always.</param>
        public SideButton(PushButton button, Func<bool> isUseful, Func<string> help)
        {
            Button = button;
            left = button.X;
            top = button.Y;
            this.isUseful = isUseful;
            this.help = help;
        }

        public PushButton Button { get; }

        public string Help => help();

        /// <summary>Goes along with its side.</summary>
        public void Follow(int leftOfSide, int topOfSide)
        {
            Button.X = leftOfSide + left;
            Button.Y = topOfSide + top;
        }

        /// <param name="isForPlayer">Whether the player can use anything of its side now.</param>
        public void Refresh(bool isForPlayer) =>
            Button.IsDim = !isForPlayer || (isUseful != null && !isUseful());
    }
}
