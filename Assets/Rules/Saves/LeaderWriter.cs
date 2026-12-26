using System;
using System.Linq;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes whom the player leads, and the block of the level about him, which has some of what stands in his own
    /// block too.
    /// </summary>
    internal sealed class LeaderWriter
    {
        // Where the block has what. The first two are three numbers of two bytes each, in parts of a unit.
        private const int PLACE = 142;
        private const int VELOCITY = 148;
        private const int YAW = 92;
        private const int YAW_IN_PARTS = 158;

        private const int SHORT_SIZE = 2;
        private const float PARTS_OF_UNIT = 8f;
        private const double PARTS_OF_TURN = 65536;
        private const double WHOLE_TURN = 360;

        private readonly LevelBlocks blocks;

        // Null when the level has none, or he is not in the file.
        private readonly Entity leader;

        // Who led in the save, as far as he is still there: the first of whom it says so. Null for none.
        private readonly Entity led;

        /// <param name="blocks">Get what is about the leader.</param>
        public LeaderWriter(Level level, LevelBlocks blocks)
        {
            this.blocks = blocks;
            leader = EntitiesInFile.Has(level.Leader) ? level.Leader : null;
            led = level.Entities.FirstOrDefault(entity => entity.Number != SaveContents.WORLD && Led(entity));
            IsAnother = leader != null && !Led(leader);
        }

        /// <summary>
        /// Whether the blocks were written when somebody else had the lead, as when he was made since.
        /// </summary>
        public bool IsAnother { get; }

        /// <param name="change">Of anybody but the world.</param>
        public void Write(EntityChange change)
        {
            bool leads = change.Now == leader;
            bool isOther = IsAnother && (leads || Led(change.Saved));
            if (isOther)
            {
                // Only one can have the lead. Who had it may be gone from the level.
                change.Numbers.Whole(EntityPlaces.LEADS, leads ? 1 : 0);
            }

            if (change.Saved.Walk != null)
            {
                WriteWhoMovesHim(change, isOther);
            }

            if (leads && blocks.Has(BlockKinds.LEADER))
            {
                WriteBlock(change.Saved);
            }
        }

        private static bool Led(Entity entity) => entity.Unread != null && Led(SavedEntity.Of(entity.Unread));

        private static bool Led(in SavedEntity saved) => saved.Numbers.Whole(EntityPlaces.LEADS) != 0;

        private static bool Talks(Entity entity) => entity.Talk != null && entity.Talk.IsTalking;

        // The player moves who leads, but not while he talks: then he is held.
        private void WriteWhoMovesHim(EntityChange change, bool isOther)
        {
            bool leads = change.Now == leader;
            bool isHeld = leads && Talks(change.Now);
            bool wasHeld = change.Now == led && Talks(change.Was);
            if (isHeld != wasHeld)
            {
                change.Numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.IS_HELD, isHeld);
            }

            if (isHeld != wasHeld || isOther)
            {
                change.Walk.Bits(WalkPlaces.BITS, WalkPlaces.IS_PLAYED, leads && !isHeld);
            }
        }

        // The block is about the one who led. If that is somebody else, nothing in it is right.
        private void WriteBlock(in SavedEntity saved)
        {
            if (IsAnother || leader.Place != saved.Three(EntityPlaces.PLACE))
            {
                WriteParts(blocks.Change(BlockKinds.LEADER), PLACE, leader.Place);
            }

            if (IsAnother || leader.Velocity != saved.Three(EntityPlaces.VELOCITY))
            {
                WriteParts(blocks.Change(BlockKinds.LEADER), VELOCITY, leader.Velocity);
            }

            float yaw = leader.Angles.Y;
            if (IsAnother || yaw != saved.Three(EntityPlaces.ANGLES).Y)
            {
                Draft block = blocks.Change(BlockKinds.LEADER);
                block.Number(YAW, yaw);

                // Whole turns are dropped, and what is below 0 comes round from above.
                block.Short(YAW_IN_PARTS, unchecked((int)(long)(yaw * PARTS_OF_TURN / WHOLE_TURN)));
            }
        }

        private static void WriteParts(Draft block, int at, Vector3 three)
        {
            block.Short(at, PartsOf(three.X));
            block.Short(at + SHORT_SIZE, PartsOf(three.Y));
            block.Short(at + 2 * SHORT_SIZE, PartsOf(three.Z));
        }

        // What is too much for two bytes is the nearest that is not.
        private static int PartsOf(float number) =>
            (int)Math.Clamp(number * PARTS_OF_UNIT, short.MinValue, short.MaxValue);
    }
}
