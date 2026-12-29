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
        /// <summary>
        /// Where the number of the leader stands in his block, in that of the camera, and in the first block behind its
        /// names. The first program finds it anew in a frame or two, so that an old one does no harm.
        /// </summary>
        public const int NUMBER_IN_OWN = 76;
        public const int NUMBER_IN_VIEW = 2196;
        public const int NUMBER_IN_TEXTS = 281952;

        // Two who lead do not walk as the others do.
        private const string ROLLS = "character_pal";
        private const string HOVERS = "character_democratus";

        // Where the block has what. The first two are three numbers of two bytes each, in parts of a unit.
        private const int PLACE = 142;
        private const int VELOCITY = 148;
        private const int YAW = 92;
        private const int YAW_IN_PARTS = 158;

        private const int SHORT_SIZE = 2;
        private const float PARTS_OF_UNIT = 8f;
        private const double PARTS_OF_TURN = 65536;
        private const double WHOLE_TURN = 360;

        private readonly Level level;
        private readonly LevelBlocks blocks;

        // Null when the level has none, or he is not in the file.
        private readonly Entity leader;

        // Who led in the save, as far as he is still there: the first of whom it says so. Null for none.
        private readonly Entity led;

        /// <param name="blocks">Get what is about the leader.</param>
        /// <param name="inFile">Says who is in the file.</param>
        public LeaderWriter(Level level, LevelBlocks blocks, EntitiesInFile inFile)
        {
            this.level = level;
            this.blocks = blocks;
            leader = inFile.Has(level.Leader) ? level.Leader : null;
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

            WriteWhoMovesHim(change, isOther);
            if (leads && blocks.Has(BlockKinds.LEADER))
            {
                WriteBlock(change.Saved);
            }
        }

        /// <summary>Writes who leads into the blocks of the level that name him, when that is somebody else.</summary>
        /// <param name="texts">What the first of the blocks says.</param>
        public void WriteNumber(SavedTexts texts)
        {
            if (!IsAnother)
            {
                return;
            }

            if (blocks.Has(BlockKinds.LEADER))
            {
                blocks.Change(BlockKinds.LEADER).Whole(NUMBER_IN_OWN, leader.Number);
            }

            if (blocks.Find(BlockKinds.CAMERA) is Piece view && view.Length >= NUMBER_IN_VIEW + Piece.NUMBER_SIZE)
            {
                blocks.Change(BlockKinds.CAMERA).Whole(NUMBER_IN_VIEW, leader.Number);
            }

            blocks.Change(BlockKinds.TEXTS).Whole(texts.BehindNames + NUMBER_IN_TEXTS, leader.Number);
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
            if (isOther)
            {
                WritePassed(change, isHeld);
            }
            else if (isHeld != wasHeld)
            {
                change.Numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.IS_HELD, isHeld);
            }

            if (change.Saved.Walk != null && (isHeld != wasHeld || isOther))
            {
                change.Walk.Bits(WalkPlaces.BITS, WalkPlaces.IS_PLAYED, leads && !isHeld);
            }
        }

        // What the first program does to the two when the lead goes from one to the other: who gets it is free and
        // moves as a leader, and who gave it and comes along behind is held until he leads again.
        private void WritePassed(EntityChange change, bool isHeld)
        {
            Draft numbers = change.Numbers;
            if (change.Now == leader)
            {
                numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.IS_KEPT_BACK, false);
                numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.IS_HELD, isHeld);
                numbers.Whole(NewPlaces.MOVES, change.Class switch
                {
                    ROLLS => SavedMoves.AS_ROLLER,
                    HOVERS => SavedMoves.AS_HOVERER,
                    _ => SavedMoves.BEHIND_LEADER,
                });
            }
            else if (change.Now.Walk != null && WalkWriter.FollowsLeader(change.Now.Walk, level))
            {
                numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.IS_HELD, true);
                numbers.Whole(NewPlaces.MOVES, SavedMoves.BEHIND_LEADER);
            }
            else
            {
                numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.IS_HELD, false);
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
