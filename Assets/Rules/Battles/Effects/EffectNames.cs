namespace Overdue.Battles
{
    /// <summary>The names of the effects that do something by themselves.</summary>
    internal static class EffectNames
    {
        // The statuses: four of the body, and four of the mind.
        public const string SLOW = "slow";
        public const string POISON = "poison";
        public const string FREEZE = "freeze";
        public const string BURN = "burn";
        public const string BANE = "bane";
        public const string WINKY = "winky";
        public const string NUTS = "nuts";
        public const string PSYSLAVE = "psyslave";

        // The others with a time.
        public const string COLOR_STUN = "color_stun";
        public const string FATIMA_SCREEN = "fatimascreen";
        public const string MYSTIC_SPHERE = "myssphere";
        public const string FIRE_FURY = "firefury";
        public const string STEALTH = "stealth";

        // What keeps something off. A protection from one status alone is called this and the status.
        public const string PROTECTION = "prot_";
        public const string PROTECTS_BODY = "prot_physical";
        public const string PROTECTS_MIND = "prot_mind";
        public const string PROTECTS_FROM_STATUSES = "prot_statuseffects";
        public const string INVULNERABLE = "invulnerable";

        // What does its work at once.
        public const string ADD_HEALTH = "add_hp";
        public const string BOON = "boon";
        public const string HARM = "hp";
        public const string ADD_NRG = "add_nrg";
        public const string NRG = "nrg";
        public const string RESURRECT = "resurrect";

        // What is there and goes on doing something.
        public const string REGENERATE = "regenerate";
        public const string ADD_BOUGE = "add_bouge";
        public const string START_BOUGE = "start_bouge";
    }
}
