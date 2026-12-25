namespace Overdue.Particles
{
    /// <summary>How many particles the sprays of a level may still have, all together.</summary>
    internal sealed class SprayRoom
    {
        private const int ALL = 1024;

        private int left = ALL;

        /// <summary>Takes the room for one.</summary>
        /// <returns>False when there is none.</returns>
        public bool TryTake()
        {
            if (left == 0)
            {
                return false;
            }

            left--;
            return true;
        }

        public void GiveBack() => left++;
    }
}
