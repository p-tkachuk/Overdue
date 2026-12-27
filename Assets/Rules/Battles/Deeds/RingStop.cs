namespace Overdue.Battles
{
    /// <summary>Somebody whom the ring of a blow can come to.</summary>
    internal sealed class RingStop
    {
        /// <param name="number">What rises from him then; null for nothing.</param>
        /// <param name="distance">From the one who strikes, as both stood when the script began.</param>
        public RingStop(Fighter who, Rising number, float distance)
        {
            Who = who;
            Number = number;
            Distance = distance;
        }

        public Fighter Who { get; }

        public Rising Number { get; }

        public float Distance { get; }
    }
}
