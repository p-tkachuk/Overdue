using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>Who of a level gets into its file, and with what.</summary>
    internal sealed class EntitiesInFile
    {
        private readonly Level level;
        private readonly Party party;
        private readonly Companions companions;

        /// <param name="party">That of the story which is written with the level.</param>
        /// <param name="companions">Asked who is somebody of the party.</param>
        public EntitiesInFile(Level level, Party party, Companions companions)
        {
            this.level = level;
            this.party = party;
            this.companions = companions;
        }

        /// <param name="entity">One that is in the level; null for none.</param>
        public bool Has(Entity entity)
        {
            if (entity == null)
            {
                return false;
            }

            if (entity.Unread == null)
            {
                return NewEntityMaker.CanMake(entity);
            }

            // Who has joined is written by the first program only while he leads, as it makes him anew from the party.
            // Who has left the party since is made by nobody.
            return entity == level.Leader
                || !SavedEntity.Of(entity.Unread).Has(EntityPlaces.STATE_BITS, EntityBits.HAS_JOINED)
                || !companions.AreIn(party, entity);
        }

        /// <summary>Whether his block about how he walks is there and says something.</summary>
        /// <param name="entity">One that is in the file.</param>
        public static bool HasWalk(Entity entity) => entity.Unread == null
            ? NewWalk.IsFor(entity.Kind) : SavedEntity.Of(entity.Unread).Walk != null;
    }
}
