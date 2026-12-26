using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>Who of a level gets into its file, and with what.</summary>
    internal static class EntitiesInFile
    {
        /// <param name="entity">One that is in the level; null for none.</param>
        public static bool Has(Entity entity) =>
            entity != null && (entity.Unread != null || NewEntityMaker.CanMake(entity));

        /// <summary>Whether his block about how he walks is there and says something.</summary>
        /// <param name="entity">One that is in the file.</param>
        public static bool HasWalk(Entity entity) => entity.Unread == null
            ? NewWalk.IsFor(entity.Kind) : SavedEntity.Of(entity.Unread).Walk != null;
    }
}
