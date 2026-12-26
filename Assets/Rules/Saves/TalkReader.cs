using System;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Gives somebody what a save has of his talk, and the yaw to which he turns back after it. Both stand in the block
    /// about how he walks, also for one of whom nothing else is known there.
    /// </summary>
    internal sealed class TalkReader
    {
        // 0 would say that he looks after nobody.
        private const long FIRST_TICK = 1;

        private readonly Level level;

        /// <param name="level">All its entities are there: anybody can be the other one.</param>
        public TalkReader(Level level)
        {
            this.level = level;
        }

        /// <param name="entity">It stands in its place already.</param>
        /// <param name="saved">Null when the save says nothing about it: then it stays as it is.</param>
        public void Read(Entity entity, SavedWalk? saved)
        {
            if (saved is SavedWalk from)
            {
                entity.HomeYaw = from.YawAtHome;
                entity.Talk = TalkOf(from);
            }
        }

        private TalkState TalkOf(in SavedWalk from)
        {
            if (!from.IsTalking && !from.TurnsBack && !from.Watches)
            {
                return null;
            }

            return new TalkState
            {
                With = from.With == WalkPlaces.NOBODY ? null : level.Find(from.With),
                IsTalking = from.IsTalking,
                Turns = from.TurnsInTalk,
                Stays = from.Stays,
                TurnsBack = from.TurnsBack,
                WatchesUntil = from.Watches ? Math.Max(from.WatchesUntil, FIRST_TICK) : 0,
            };
        }
    }
}
