using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes what the kind of somebody or something gives to a new block. How they look is not among it, as that is
    /// written as it is now.
    /// </summary>
    internal sealed class NewKinds
    {
        private readonly Level level;
        private readonly Deeds deeds;

        /// <param name="deeds">Those of the save that is written.</param>
        public NewKinds(Level level, Deeds deeds)
        {
            this.level = level;
            this.deeds = deeds;
        }

        /// <param name="block">Of one with a kind. It has all that its words say.</param>
        public void Write(NewBlock block)
        {
            Entity entity = block.Entity;
            Draft numbers = block.Numbers;
            Nature nature = entity.Kind.Nature;
            bool follows = entity.Walk != null && WalkWriter.FollowsLeader(entity.Walk, level);
            bool hasGait = WalkMaker.Walks(entity.Kind);
            numbers.Whole(NewPlaces.MOVES, follows ? SavedMoves.BEHIND_LEADER : MoveOf(nature));
            numbers.Whole(
                NewPlaces.STOPPED_BY, NewWalk.IsFor(entity.Kind) ? SavedMoves.AS_PEOPLE : SavedMoves.BY_NOTHING);
            numbers.Bits(EntityPlaces.STATE_BITS, StateOf(nature), true);
            numbers.Bits(EntityPlaces.SEEN_BITS, EntityBits.IS_SOMEBODY, hasGait);
            numbers.Bits(NewPlaces.KIND_BITS, EntityBits.HAS_KIND, nature != Nature.Nest);
            numbers.Bits(NewPlaces.KIND_BITS, EntityBits.IS_FLYER, nature == Nature.Flyer);
            numbers.Bits(NewPlaces.KIND_BITS, EntityBits.HAS_SHADOW, entity.Kind.HasShadow);
            bool isTouched = hasGait && block.Has(WordKeys.TARGET);
            numbers.Whole(NewPlaces.DEED_WHEN_STOPPED, deeds.None);
            numbers.Whole(NewPlaces.DEED_WHEN_TOUCHED, isTouched ? deeds.WalkerIsTouched : deeds.None);
            numbers.Whole(EntityPlaces.DEED_WHEN_USED, deeds.None);
            numbers.Whole(EntityPlaces.NEXT_DEED, nature == Nature.Flyer ? deeds.FlyerGoesOn : deeds.None);
            if (hasGait)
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
            Nature.Flyer => SavedMoves.AS_FLYER,
            _ => SavedMoves.NOT,
        };

        private static int StateOf(Nature nature) => nature switch
        {
            Nature.Pickup => EntityBits.CAN_BE_TAKEN,
            Nature.Chest => EntityBits.IS_FULL,
            Nature.Member => EntityBits.IS_MEMBER,
            Nature.Flyer => EntityBits.CAN_FLY,
            _ => 0,
        };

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
