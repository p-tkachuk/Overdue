namespace Overdue.Battles
{
    /// <summary>The names of the effects that say how a blow goes, on the blow itself or on somebody.</summary>
    internal static class BlowWords
    {
        // Of a blow.
        public const string TAUNT = "taunt";
        public const string NEVER_MISSES = "nevermiss";
        public const string NO_HARM = "nodamage";

        /// <summary>Of a blow that makes somebody reel, and on one who does.</summary>
        public const string REELS = "color_stun";

        // On somebody.
        public const string INVULNERABLE = "invulnerable";
        public const string FURY = "firefury";
        public const string FROZEN = "freeze";
        public const string HIDES = "stealth";
        public const string SCREEN = "fatimascreen";
        public const string BEEFINESS = "add_beefiness";
        public const string BETTER_WEAPON = "damage_factor";
    }
}
