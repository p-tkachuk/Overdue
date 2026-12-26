using Overdue.Levels;

namespace Overdue.Scenes
{
    internal static class LevelPresence
    {
        /// <summary>Whether somebody is still in a level. Nobody is not.</summary>
        public static bool Has(this Level level, Entity entity) =>
            entity != null && level.Find(entity.Number) == entity;
    }
}
