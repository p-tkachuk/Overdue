using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>
    /// The movers of one level. They keep nothing for themselves that they could not find in the level's record again.
    /// Dropped with the level.
    /// </summary>
    public interface IMoversRun
    {
        /// <summary>
        /// One tick of an entity that <see cref="Driver.Mover"/> drives. Asked for each of them once in every tick, in
        /// the order of their numbers, after <see cref="Level.Ticks"/> has gone up.
        /// </summary>
        void Tick(Entity entity);

        /// <summary>Somebody uses a thing: the player with a key, or one who walks into a door.</summary>
        /// <param name="used">Anything in the level. Nothing happens to one that cannot be used.</param>
        /// <param name="user">Null for nobody.</param>
        void Use(Entity used, Entity user);

        /// <summary>Uses everything in the level that has a name, as dialogs, scenes and the console do.</summary>
        void UseNamed(string name);

        /// <summary>
        /// Somebody touches a thing. For a zone this is told in every frame in which his box touches it, also when he
        /// stands still and while a scene has him; for a body when he has run into it or stands on it. What goes off
        /// only once, or again after a while, is decided here.
        /// </summary>
        /// <param name="met">Anything in the level. Nothing happens for one that heeds no touch.</param>
        /// <param name="mover">The leader, or another who walks.</param>
        void Touch(Entity met, Entity mover);
    }
}
