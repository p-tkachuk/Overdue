using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>By which kind of command an actor got somebody.</summary>
    internal enum Way
    {
        /// <summary>By his entry of the dialogs, or by his place in the party.</summary>
        Entry,

        Class,

        /// <summary>As one of the two between whom the script is played.</summary>
        Pair,

        /// <summary>By his number in a battle.</summary>
        Number,

        /// <summary>He was made for the actor.</summary>
        Made,
    }

    /// <summary>Somebody or something of the level whom an actor has, and what becomes of him afterwards.</summary>
    internal sealed class Grip
    {
        private Grip(Entity entity, Way way, bool isMade, Kept kept)
        {
            Entity = entity;
            Way = way;
            IsForItself = way != Way.Pair;
            IsMade = isMade;
            Kept = kept;
        }

        public Entity Entity { get; }

        public Way Way { get; private set; }

        /// <summary>Whether he was made for the script, and goes with it.</summary>
        public bool IsMade { get; }

        /// <summary>What he gets back; nothing for one who was made.</summary>
        public Kept Kept { get; }

        /// <summary>Whether the script has him for itself, so that no other can have him.</summary>
        public bool IsForItself { get; }

        /// <summary>Whether he stays in the level though he was made for the script.</summary>
        public bool Stays { get; set; }

        /// <summary>Whether he keeps the model that he has when he is let go of.</summary>
        public bool KeepsModel { get; set; }

        /// <summary>Whether the actor has got him since everybody was put where the script has him.</summary>
        public bool IsNew { get; set; } = true;

        /// <summary>That of one who was in the level before. What he has now is noted.</summary>
        public static Grip On(Entity entity, Way way) => new Grip(entity, way, false, Kept.Of(entity));

        public static Grip OnMade(Entity entity) => new Grip(entity, Way.Made, true, default);

        /// <summary>
        /// An actor gets him whom the script has for itself already. It still does, whichever the way, and what he will
        /// get back stays as it was noted.
        /// </summary>
        public void PassOn(Way way)
        {
            Way = way;
            IsNew = true;
        }
    }
}
