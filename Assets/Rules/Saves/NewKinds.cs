using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes what the kind of somebody or something gives to a new block. How they look is not among it, as that is
    /// written as it is now.
    /// </summary>
    internal sealed class NewKinds
    {
        // How far below somebody the ground is looked for, and how steep it may be: by so much its side has to face
        // upwards.
        private const float GROUND_BELOW = 4f;
        private const float LEAST_UPWARDS = 0.7f;

        // What holds somebody, of the map and of the bodies.
        private const Matter HOLDS = Matter.Solid | Matter.Window | Matter.PlayerFence | Matter.CharacterFence;

        private readonly Level level;

        public NewKinds(Level level)
        {
            this.level = level;
        }

        /// <param name="block">Of one with a kind. It has all that its words say.</param>
        public void Write(NewBlock block)
        {
            Entity entity = block.Entity;
            Draft numbers = block.Numbers;
            Nature nature = entity.Kind.Nature;
            bool follows = entity.Walk != null && WalkWriter.FollowsLeader(entity.Walk, level);
            bool hasGait = WalkMaker.Walks(entity.Kind);
            int moves = follows ? SavedMoves.BEHIND_LEADER : MoveOf(nature);
            numbers.Whole(NewPlaces.MOVES, moves);
            numbers.Whole(NewPlaces.STOPPED_BY, NewWalk.IsFor(entity.Kind) ? SavedMoves.AS_PEOPLE : StoppedBy(nature));
            numbers.Bits(EntityPlaces.STATE_BITS, StateOf(nature), true);
            numbers.Bits(EntityPlaces.SEEN_BITS, EntityBits.IS_SOMEBODY, hasGait);
            numbers.Bits(NewPlaces.KIND_BITS, EntityBits.HAS_KIND, nature != Nature.Nest && nature != Nature.Sprite);
            numbers.Bits(NewPlaces.KIND_BITS, EntityBits.IS_FLYER, nature == Nature.Flyer);
            numbers.Bits(NewPlaces.KIND_BITS, EntityBits.IS_SPRITE, nature == Nature.Sprite);
            numbers.Bits(NewPlaces.KIND_BITS, EntityBits.HAS_SHADOW, entity.Kind.HasShadow);
            if (moves == SavedMoves.AS_WALKER)
            {
                WriteGround(entity, numbers);
            }

            bool isTouched = hasGait && block.Has(WordKeys.TARGET);
            numbers.Whole(NewPlaces.DEED_WHEN_STOPPED, Deeds.NONE);
            numbers.Whole(NewPlaces.DEED_WHEN_TOUCHED, isTouched ? Deeds.WALKER_IS_TOUCHED : Deeds.NONE);
            numbers.Whole(EntityPlaces.DEED_WHEN_USED, Deeds.NONE);
            numbers.Whole(EntityPlaces.NEXT_DEED, nature == Nature.Flyer ? Deeds.FLYER_GOES_ON : Deeds.NONE);
            if (hasGait || nature is Nature.Floater or Nature.Hoverer or Nature.Roller)
            {
                WriteGait(entity, numbers);
            }
        }

        private static int MoveOf(Nature nature) => nature switch
        {
            Nature.Puppet => SavedMoves.AS_PUPPET,
            Nature.Character => SavedMoves.AS_WALKER,
            Nature.Member => SavedMoves.AS_WALKER,
            Nature.Scavenger => SavedMoves.AS_WALKER,
            Nature.KeyItem => SavedMoves.AS_WALKER,
            Nature.Flyer => SavedMoves.AS_FLYER,
            Nature.Sprite => SavedMoves.AS_SPRITE,
            Nature.Floater => SavedMoves.AS_FLOATER,
            Nature.Hoverer => SavedMoves.AS_HOVERER,
            Nature.Roller => SavedMoves.AS_ROLLER,
            _ => SavedMoves.NOT,
        };

        // For those who have no block about how they walk. The others are stopped as people are.
        private static int StoppedBy(Nature nature) => nature switch
        {
            Nature.Floater => SavedMoves.AS_FLOATERS,
            Nature.Sprite => SavedMoves.AS_SPRITES,
            _ => SavedMoves.BY_NOTHING,
        };

        private static int StateOf(Nature nature) => nature switch
        {
            Nature.Pickup => EntityBits.CAN_BE_TAKEN,
            Nature.Chest => EntityBits.IS_FULL,
            Nature.Member => EntityBits.IS_MEMBER,
            Nature.Flyer => EntityBits.CAN_FLY,
            _ => 0,
        };

        // The first program looks for the ground of everybody who walks before it ever saves, a little below him.
        // On a slope that is too steep nobody stands; who is in something counts as standing, but on nothing.
        private void WriteGround(Entity entity, Draft numbers)
        {
            if (level.Space == null)
            {
                return;
            }

            var obstacles = new Obstacles(HOLDS, HOLDS | Matter.Somebody, entity);
            Meeting meeting = level.Space.Move(
                entity.Place, entity.Place - Vector3.UnitZ * GROUND_BELOW, entity.Lowest, entity.Highest, obstacles);
            if (meeting.Normal.Z < LEAST_UPWARDS && !meeting.BeginsInside)
            {
                return;
            }

            numbers.Bits(NewPlaces.KIND_BITS, EntityBits.IS_ON_GROUND, true);
            if (!meeting.BeginsInside)
            {
                numbers.Whole(NewPlaces.STANDS_ON, meeting.Entity?.Number ?? SaveContents.WORLD);
            }
        }

        private static void WriteGait(Entity entity, Draft numbers)
        {
            float size = entity.Look.Scale.Y;
            numbers.Number(NewPlaces.WALK_SPEED, entity.Kind.WalkSpeed * size);
            numbers.Number(NewPlaces.RUN_SPEED, entity.Kind.RunSpeed * size);
            numbers.Number(EntityPlaces.OWN_SPEED, entity.Kind.Speed);
            numbers.Number(NewPlaces.YAW, entity.Angles.Y);
        }
    }
}
