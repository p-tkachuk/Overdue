using Overdue.Levels;

namespace Overdue.Talks
{
    /// <summary>One of the two ends of the view.</summary>
    internal enum ViewSide
    {
        /// <summary>The one it is seen from.</summary>
        From,

        /// <summary>The one it looks at.</summary>
        To,
    }

    /// <summary>The two ends between which a talk is seen. Each can be missing, and at first both are.</summary>
    internal sealed class ViewEnds
    {
        private readonly Level level;
        private ViewEnd from;
        private ViewEnd to;

        public ViewEnds(Level level)
        {
            this.level = level;
        }

        public ViewEnd From => from;

        public ViewEnd To => to;

        public bool AreBothMissing => from.IsMissing && to.IsMissing;

        public bool IsOneMissing => from.IsMissing || to.IsMissing;

        /// <param name="end">A missing one takes away what was there.</param>
        public void Set(ViewSide side, in ViewEnd end)
        {
            if (side == ViewSide.From)
            {
                from = end;
            }
            else
            {
                to = end;
            }
        }

        public void Clear()
        {
            from = default;
            to = default;
        }

        /// <summary>Takes away an end that has left the level.</summary>
        /// <returns>Whether the last one was lost by that. When there was none before, that is no loss.</returns>
        public bool LoseLast()
        {
            bool isFromGone = IsGone(from);
            bool isToGone = IsGone(to);
            from = isFromGone ? default : from;
            to = isToGone ? default : to;
            return (isFromGone || isToGone) && AreBothMissing;
        }

        private bool IsGone(in ViewEnd end) => end.Entity != null && level.Find(end.Entity.Number) != end.Entity;
    }
}
