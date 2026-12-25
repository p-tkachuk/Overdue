namespace Overdue.Animations
{
    /// <summary>What somebody does, as far as it can be seen from how he moves.</summary>
    internal enum Line
    {
        /// <summary>It is not known yet: until now he did what he was asked for.</summary>
        Unknown,

        Standing,

        /// <summary>He turns on the spot.</summary>
        Turning,

        Forwards,
        Backwards,
        Running,

        /// <summary>He has no gait, and only a frame of walking, or of walking backwards.</summary>
        Gliding,
        GlidingBackwards,

        /// <summary>It is a thing, or he is in the air, and the height stays the same.</summary>
        Drifting,

        /// <summary>The same, and it goes up or down.</summary>
        Falling,
    }
}
