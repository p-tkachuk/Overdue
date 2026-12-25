using Overdue.Holding;

namespace Overdue.Showing
{
    /// <summary>
    /// Where everybody who can have the view looks from. Held by Play, which shows the one of
    /// <see cref="Holds.Of(Things)"/>. Each writes his own, and may read the others, to go on from where one of them
    /// looked.
    /// </summary>
    public sealed class Views
    {
        private readonly Eye[] eyes = new Eye[(int)Holder.Tool + 1];

        public Eye this[Holder holder]
        {
            get => eyes[(int)holder];
            set => eyes[(int)holder] = value;
        }
    }
}
