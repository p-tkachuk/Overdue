namespace Overdue.Scenes
{
    /// <summary>
    /// What a playing script has set for one of its actors. All but <see cref="Grip"/> counts for whomever he gets.
    /// </summary>
    internal sealed class Role
    {
        /// <summary>
        /// Whom he has; null for nobody. It can be somebody who is not in the level any more, so ask
        /// <see cref="Casting.GripOf"/>.
        /// </summary>
        public Grip Grip { get; set; }

        /// <summary>Whether he stands on the ground below his place, and upright.</summary>
        public bool IsOnFloor { get; set; }

        /// <summary>Whether his roll goes the other way round.</summary>
        public bool IsRollTurned { get; set; }

        public Spin Spin { get; } = new Spin();
    }
}
