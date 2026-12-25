using System;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Movers;

namespace Overdue.Leading
{
    /// <summary>What would come of choosing an entity as it stands now. That of null cannot be chosen.</summary>
    internal readonly struct Choice
    {
        private const string TO_TALK = "sequence";
        private const string FOR_SKILL = "wsequence";

        // An entry that begins so says that the thing is to be used.
        private const string TO_USE = "9999:9999";

        // The entry of the dialogs; null for none.
        private readonly string entry;

        /// <param name="isForSkill">Whether it is chosen for the leader's skill, and not to talk.</param>
        public Choice(Entity entity, bool isForSkill)
        {
            Entity = entity;
            entry = EntryOf(entity, isForSkill ? FOR_SKILL : TO_TALK);
            IsToPickUp = entity != null && !entity.IsEmpty
                && (entity.Kind?.Nature == Nature.Pickup || entity.Kind?.Nature == Nature.Chest);
        }

        public Entity Entity { get; }

        /// <summary>Whether it is something to pick up or to open, with an entry or without.</summary>
        public bool IsToPickUp { get; }

        public bool HasEntry => entry != null;

        public bool IsPossible => HasEntry || IsToPickUp;

        /// <summary>
        /// Whether it is made to be used, as a door is. That stays so while it would be chosen for a skill.
        /// </summary>
        public bool IsMadeForUse => IsToUse(EntryOf(Entity, TO_TALK));

        /// <summary>Chooses it. It has to be possible.</summary>
        public void Make(IRequests requests, IMoversRun movers, Entity leader)
        {
            if (IsToUse(entry))
            {
                movers.Use(Entity, leader);
            }
            else if (HasEntry)
            {
                requests.Talk(Entity, entry);
            }
            else
            {
                requests.PickUp(Entity);
            }
        }

        private static bool IsToUse(string entry) =>
            entry != null && entry.StartsWith(TO_USE, StringComparison.Ordinal);

        private static string EntryOf(Entity entity, string word) =>
            entity != null && entity.Words.TryGetValue(word, out string entry) && !string.IsNullOrEmpty(entry)
                ? entry
                : null;
    }
}
