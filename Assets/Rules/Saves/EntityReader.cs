using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// What the blocks of entities say, as the entities that would be made of them now. One is made for each time that
    /// a level is written.
    /// </summary>
    internal sealed class EntityReader
    {
        private readonly EntityMaker entities;
        private readonly MoverMaker movers;
        private readonly WalkMaker walkers;
        private readonly TalkReader talkers;

        // Entities are only made in a level. Nobody else ever sees this one.
        private readonly Level before;

        /// <param name="level">The one that is written.</param>
        public EntityReader(Level level, EntityMaker entities, SavedCorners corners, TrainCorners trainCorners)
        {
            this.entities = entities;
            movers = new MoverMaker(level, trainCorners);
            walkers = new WalkMaker(level, corners);
            talkers = new TalkReader(level);
            before = new Level(level.Map) { Ticks = level.Ticks, Lamp = level.Lamp };
        }

        /// <summary>To be asked for one after the other, by their numbers.</summary>
        /// <returns>
        /// It has the words and the kind that the entity has now. How fast it goes is there for all, and not only for
        /// the leader and for who flies.
        /// </returns>
        public Entity Read(Entity now, in SavedEntity saved)
        {
            Entity was = before.Add(now.Number, now.Words, now.Kind);
            entities.Read(was, saved, before);
            was.Velocity = saved.Three(EntityPlaces.VELOCITY);
            was.Mover = movers.Make(now, saved);
            was.Walk = walkers.Make(now, saved.Walk);
            talkers.Read(was, saved.Walk);
            return was;
        }
    }
}
