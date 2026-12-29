using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes what somebody does in a talk and after it. That goes by itself: whether anything of his way is written
    /// too makes no difference to it.
    /// </summary>
    internal sealed class TalkWriter
    {
        // All bits that are written anew, but for the one that is shared with a wait.
        private const int KNOWN_BITS = WalkPlaces.TALKS | WalkPlaces.STAYS | WalkPlaces.TURNS_BACK | WalkPlaces.WATCHES;

        private readonly Level level;
        private readonly EntitiesInFile inFile;

        /// <param name="inFile">Says who is in the file.</param>
        public TalkWriter(Level level, EntitiesInFile inFile)
        {
            this.level = level;
            this.inFile = inFile;
        }

        /// <summary>Writes the yaw to which somebody turns back.</summary>
        /// <param name="change">Of one whom a save had. A new one has it in his new block.</param>
        public static void WriteYawAtHome(EntityChange change)
        {
            int yaw = Words.CutOff(change.Now.HomeYaw);

            // By the number as it was read, as one that is very large is not quite the same any more.
            if (change.Saved.Walk != null && yaw != Words.CutOff(change.Was.HomeYaw))
            {
                change.Walk.Whole(WalkPlaces.YAW_AT_HOME, yaw);
            }
        }

        /// <summary>
        /// Writes his talk. To be asked before the <see cref="WalkWriter"/>, which can need the shared bit for a wait
        /// once the talk is over.
        /// </summary>
        public void Write(EntityChange change)
        {
            if (change.Saved.Walk == null)
            {
                return;
            }

            TalkState now = Says(change.Now.Talk) ? change.Now.Talk : new TalkState();
            TalkState was = change.Was.Talk ?? new TalkState();
            bool turns = now.IsTalking && (now.Turns || WaitsToTurn(change.Now.Walk));
            if (turns != was.Turns || !IsSame(now, was))
            {
                Write(change.Walk, now, was, turns);
            }
        }

        private void Write(Draft row, TalkState now, TalkState was, bool turns)
        {
            bool isThere = now.With != null && level.Find(now.With.Number) == now.With && inFile.Has(now.With);
            row.Whole(WalkPlaces.WITH, isThere ? now.With.Number : WalkPlaces.NOBODY);
            row.Bits(WalkPlaces.BITS, KNOWN_BITS, false);
            row.Bits(WalkPlaces.BITS, BitsOf(now), true);
            if (now.WatchesUntil != 0)
            {
                row.Number(WalkPlaces.WATCHES_UNTIL, SavedTime.Of(now.WatchesUntil));
            }

            if (now.IsTalking || was.IsTalking)
            {
                // The first program breaks down on one who turns to somebody without such a block.
                row.Bits(WalkPlaces.BITS, WalkPlaces.TURNS, turns && isThere && EntitiesInFile.HasWalk(now.With));
            }
        }

        private static int BitsOf(TalkState now) =>
            (now.IsTalking ? WalkPlaces.TALKS : 0) | (now.Stays ? WalkPlaces.STAYS : 0)
            | (now.TurnsBack ? WalkPlaces.TURNS_BACK : 0) | (now.WatchesUntil != 0 ? WalkPlaces.WATCHES : 0);

        // One who has left the level is not the one whom his number stands for in the file, which is nobody then.
        private static bool IsSame(TalkState now, TalkState was) =>
            now.IsTalking == was.IsTalking && now.Stays == was.Stays && now.TurnsBack == was.TurnsBack
            && now.WatchesUntil == was.WatchesUntil && now.With == was.With;

        // One that neither goes on nor has left anything to do is as good as none.
        private static bool Says(TalkState talk) =>
            talk != null && (talk.IsTalking || talk.TurnsBack || talk.WatchesUntil != 0);

        // In a talk that comes to the same as to turn to the other one.
        private bool WaitsToTurn(WalkState walk) =>
            walk != null && WalkWriter.Waits(walk, level) && walk.TurnsTo != null;
    }
}
